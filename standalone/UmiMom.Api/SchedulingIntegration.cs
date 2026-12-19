using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class ScheduleRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string RequestJson { get; set; } = "";
    public string ResultJson { get; set; } = "";
    public string InputSnapshotHash { get; set; } = "";
    public string OptimizerVersion { get; set; } = "";
    public string SolverVersion { get; set; } = "";
    public string Status { get; set; } = "";
    public string Objective { get; set; } = "";
    public int Makespan { get; set; }
    public bool ValidationPassed { get; set; }
    public bool RequiresHumanApproval { get; set; }
    public bool DispatchIssued { get; set; }
}

public sealed class ScheduleRunConfiguration : IEntityTypeConfiguration<ScheduleRun>
{
    public void Configure(EntityTypeBuilder<ScheduleRun> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => x.CreatedAtUtc);
        b.Property(x => x.RequestJson).HasColumnType("TEXT").IsRequired();
        b.Property(x => x.ResultJson).HasColumnType("TEXT").IsRequired();
        b.Property(x => x.InputSnapshotHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.OptimizerVersion).HasMaxLength(80).IsRequired();
        b.Property(x => x.SolverVersion).HasMaxLength(80).IsRequired();
        b.Property(x => x.Status).HasMaxLength(40).IsRequired();
        b.Property(x => x.Objective).HasMaxLength(80).IsRequired();
    }
}

public sealed class OptimizerUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
public sealed class OptimizerRejectedException(string message) : Exception(message);

public sealed class UmiMomOptimizerClient(HttpClient http)
{
    public async Task<OptimizerResponse> SolveAsync(JsonElement request, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync("/solve", request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new OptimizerUnavailableException("The UMI-MOM optimizer service is not reachable.", ex);
        }
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
                throw new OptimizerRejectedException(body);
            if (!response.IsSuccessStatusCode)
                throw new OptimizerUnavailableException($"Optimizer returned HTTP {(int)response.StatusCode}: {body}");
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            return new OptimizerResponse(
                body,
                root.GetProperty("status").GetString() ?? "UNKNOWN",
                root.GetProperty("solver_version").GetString() ?? "unknown",
                root.GetProperty("objective").GetString() ?? "unknown",
                root.GetProperty("makespan").GetInt32(),
                root.GetProperty("validation").GetProperty("passed").GetBoolean(),
                root.GetProperty("requires_human_approval").GetBoolean(),
                root.GetProperty("dispatch_issued").GetBoolean());
        }
    }
}

public sealed record OptimizerResponse(string Json, string Status, string SolverVersion, string Objective,
    int Makespan, bool ValidationPassed, bool RequiresHumanApproval, bool DispatchIssued);

public static class PlanningOptimizerEndpoints
{
    public static IEndpointRouteBuilder MapPlanningOptimizerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/umi-mom/planning/schedules", async (JsonElement request, UmiMomDbContext db,
            UmiMomOptimizerClient optimizer, CancellationToken ct) =>
        {
            if (request.ValueKind != JsonValueKind.Object)
                return Results.BadRequest(new { error = "schedule_request_must_be_json_object" });
            var requestJson = request.GetRawText();
            if (Encoding.UTF8.GetByteCount(requestJson) > 1_000_000)
                return Results.BadRequest(new { error = "schedule_request_exceeds_1mb_limit" });
            try
            {
                var result = await optimizer.SolveAsync(request, ct);
                if (!result.ValidationPassed || result.DispatchIssued)
                    return Results.Problem("Optimizer response violated safety invariants.", statusCode: 502);
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(requestJson)));
                var run = new ScheduleRun
                {
                    RequestJson = requestJson,
                    ResultJson = result.Json,
                    InputSnapshotHash = hash,
                    OptimizerVersion = "UMI-MOM-FJSP-0.1",
                    SolverVersion = result.SolverVersion,
                    Status = result.Status,
                    Objective = result.Objective,
                    Makespan = result.Makespan,
                    ValidationPassed = result.ValidationPassed,
                    RequiresHumanApproval = result.RequiresHumanApproval,
                    DispatchIssued = result.DispatchIssued
                };
                db.Add(run);
                await db.SaveChangesAsync(ct);
                using var resultDoc = JsonDocument.Parse(result.Json);
                return Results.Created($"/api/umi-mom/planning/schedules/{run.Id}",
                    new { run.Id, run.CreatedAtUtc, run.InputSnapshotHash, result = resultDoc.RootElement.Clone() });
            }
            catch (OptimizerRejectedException ex)
            {
                return Results.UnprocessableEntity(new { error = "schedule_infeasible_or_invalid", detail = ex.Message });
            }
            catch (OptimizerUnavailableException ex)
            {
                return Results.Problem(ex.Message, statusCode: 503);
            }
        });

        endpoints.MapGet("/api/umi-mom/planning/schedules", async (UmiMomDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Set<ScheduleRun>().AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(100)
                .Select(x => new { x.Id, x.CreatedAtUtc, x.Status, x.Objective, x.Makespan,
                    x.ValidationPassed, x.RequiresHumanApproval, x.InputSnapshotHash }).ToListAsync(ct)));

        endpoints.MapGet("/api/umi-mom/planning/schedules/{id:guid}", async (Guid id, UmiMomDbContext db, CancellationToken ct) =>
        {
            var run = await db.Set<ScheduleRun>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (run is null) return Results.NotFound();
            using var doc = JsonDocument.Parse(run.ResultJson);
            return Results.Ok(new { run.Id, run.CreatedAtUtc, run.InputSnapshotHash, result = doc.RootElement.Clone() });
        });
        return endpoints;
    }
}
