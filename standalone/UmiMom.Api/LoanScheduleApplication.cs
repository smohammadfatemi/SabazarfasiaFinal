using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

public sealed record LoanScheduleApplyRequest(LoanScheduleRequest Schedule);
public sealed record LoanScheduleApplyResult(bool Applied, string? Error, IReadOnlyList<Guid> PeriodIds, LoanScheduleResult? Schedule);

public static class LoanScheduleApplicationService
{
    public static async Task<LoanScheduleApplyResult> ApplyAsync(
        UmiMomDbContext db, Guid scenarioId, LoanScheduleApplyRequest request,
        HttpContext httpContext, CancellationToken ct = default)
    {
        if (request?.Schedule is null)
            return new(false, "schedule_required", [], null);

        var scenario = await db.Scenarios.AsNoTracking().Include(x => x.Project)
            .SingleOrDefaultAsync(x => x.Id == scenarioId, ct);
        if (scenario is null) return new(false, "scenario_not_found", [], null);

        LoanScheduleResult schedule;
        try
        {
            if (request.Schedule.TotalPeriods > scenario.Project.HorizonPeriods)
                return new(false, "schedule_exceeds_scenario_horizon", [], null);

            // The current financial model stores paid interest, not accrued-but-capitalized interest.
            // Reject capitalization rather than silently misstate debt service or tax deductions.
            if (request.Schedule.GracePeriods > 0 &&
                request.Schedule.GraceInterestMode == GraceInterestMode.Capitalize)
                return new(false, "capitalized_grace_requires_separate_accrued_interest_field", [], null);

            schedule = LoanAmortizationCalculator.Calculate(request.Schedule);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return new(false, "invalid_schedule:" + (ex.ParamName ?? "input"), [], null);
        }

        var periods = await db.Periods.AsNoTracking()
            .Where(x => x.ScenarioId == scenarioId && x.PeriodNumber <= request.Schedule.TotalPeriods)
            .OrderBy(x => x.PeriodNumber).ToListAsync(ct);
        if (periods.Count != schedule.Rows.Count ||
            periods.Where((p, i) => p.PeriodNumber != i + 1).Any())
            return new(false, "scenario_periods_incomplete", [], null);

        if (periods.Any(p => p.DebtDrawdown.HasValue || p.InterestExpense.HasValue || p.PrincipalRepayment.HasValue))
            return new(false, "financing_fields_already_populated", periods.Select(p => p.Id).ToArray(), null);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        for (var i = 0; i < schedule.Rows.Count; i++)
        {
            var periodId = periods[i].Id;
            var row = schedule.Rows[i];
            var changed = await db.Periods.Where(p => p.Id == periodId &&
                    p.DebtDrawdown == null && p.InterestExpense == null && p.PrincipalRepayment == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.DebtDrawdown, row.Drawdown)
                    .SetProperty(p => p.InterestExpense, row.InterestPaid)
                    .SetProperty(p => p.PrincipalRepayment, row.PrincipalPaid), ct);
            if (changed != 1)
            {
                await transaction.RollbackAsync(ct);
                return new(false, "financing_fields_changed_during_apply", periods.Select(p => p.Id).ToArray(), null);
            }
        }

        db.SecurityAuditEvents.Add(new UmiMomSecurityAuditEvent
        {
            OccurredAtUtc = DateTime.UtcNow,
            EventType = "loan_schedule.applied",
            ActorUserId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier),
            ActorUserName = httpContext.User.Identity?.Name,
            Succeeded = true,
            RemoteIp = httpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = httpContext.Request.Headers.UserAgent.ToString() is { Length: > 0 } ua ? ua[..Math.Min(256, ua.Length)] : null,
            DetailsJson = JsonSerializer.Serialize(new
            {
                scenarioId,
                request.Schedule.Principal,
                request.Schedule.RatePerPeriod,
                request.Schedule.TotalPeriods,
                request.Schedule.DisbursementPeriod,
                request.Schedule.GracePeriods,
                request.Schedule.RepaymentMethod,
                request.Schedule.GraceInterestMode,
                request.Schedule.RoundingDigits,
                appliedPeriodIds = periods.Select(p => p.Id),
                schedule.TotalInterestPaid,
                schedule.TotalPrincipalPaid
            })
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(true, null, periods.Select(p => p.Id).ToArray(), schedule);
    }
}

public static class LoanScheduleApplicationEndpoints
{
    public static IEndpointRouteBuilder MapLoanScheduleApplicationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/umi-mom/scenarios/{scenarioId:guid}/loan-schedule/apply",
            async (Guid scenarioId, LoanScheduleApplyRequest request, UmiMomDbContext db,
                HttpContext context, CancellationToken ct) =>
            {
                var result = await LoanScheduleApplicationService.ApplyAsync(db, scenarioId, request, context, ct);
                if (result.Applied) return Results.Ok(result);
                return result.Error switch
                {
                    "scenario_not_found" => Results.NotFound(new { error = result.Error }),
                    "financing_fields_already_populated" or "financing_fields_changed_during_apply" => Results.Conflict(new { error = result.Error }),
                    "scenario_periods_incomplete" => Results.UnprocessableEntity(new { error = result.Error }),
                    _ => Results.ValidationProblem(new Dictionary<string, string[]> { ["schedule"] = [result.Error ?? "invalid_schedule"] })
                };
            });
        return app;
    }
}
