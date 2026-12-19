using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public sealed class LoanScheduleApplicationTests
{
    private static async Task<(SqliteConnection Connection, UmiMomDbContext Db, InvestmentScenario Scenario)> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UmiMomDbContext>().UseSqlite(connection).Options;
        var db = new UmiMomDbContext(options);
        await db.Database.MigrateAsync();
        var project = new InvestmentProject
        {
            Code = "LOAN-APPLY", Title = "Loan application test", CurrencyCode = "IRR",
            HorizonPeriods = 3, DiscountRatePerPeriod = .1m, CvarConfidence = .95m
        };
        var scenario = new InvestmentScenario { Project = project, Code = "BASE", Name = "Base", Probability = 1m };
        for (var period = 1; period <= 3; period++)
            scenario.Periods.Add(new InvestmentPeriod
            {
                PeriodNumber = period, Revenue = 1000m, VariableOperatingCost = 200m,
                FixedOperatingCost = 100m, CapitalExpenditure = 0m, TaxPaid = 0m,
                DepreciationExpense = 0m, ChangeInWorkingCapital = 0m, OtherNetCashFlow = 0m
            });
        db.Scenarios.Add(scenario);
        await db.SaveChangesAsync();
        return (connection, db, scenario);
    }

    private static DefaultHttpContext Actor()
    {
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, "approver-1"),
            new Claim(ClaimTypes.Name, "finance-approver")
        ], "test");
        return new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
    }

    private static LoanScheduleApplyRequest Request(GraceInterestMode grace = GraceInterestMode.PayInterest) =>
        new(new LoanScheduleRequest(900m, .1m, 3, 1, grace == GraceInterestMode.Capitalize ? 1 : 0,
            LoanRepaymentMethod.EqualPrincipal, grace));

    [Fact]
    public async Task Applies_schedule_atomically_and_writes_immutable_audit_event()
    {
        var (connection, db, scenario) = await CreateAsync();
        await using (connection)
        await using (db)
        {
            var result = await LoanScheduleApplicationService.ApplyAsync(db, scenario.Id, Request(), Actor());
            Assert.True(result.Applied);
            Assert.Equal(3, result.PeriodIds.Count);
            var periods = await db.Periods.AsNoTracking().Where(x => x.ScenarioId == scenario.Id).OrderBy(x => x.PeriodNumber).ToListAsync();
            Assert.Equal(900m, periods[0].DebtDrawdown);
            Assert.Equal(90m, periods[0].InterestExpense);
            Assert.Equal(300m, periods[0].PrincipalRepayment);
            Assert.Equal(60m, periods[1].InterestExpense);
            var audit = await db.SecurityAuditEvents.SingleAsync();
            Assert.Equal("loan_schedule.applied", audit.EventType);
            Assert.Equal("approver-1", audit.ActorUserId);
            Assert.Contains(scenario.Id.ToString(), audit.DetailsJson);
        }
    }

    [Fact]
    public async Task Refuses_to_overwrite_any_existing_manual_financing_value()
    {
        var (connection, db, scenario) = await CreateAsync();
        await using (connection)
        await using (db)
        {
            var first = await db.Periods.SingleAsync(x => x.ScenarioId == scenario.Id && x.PeriodNumber == 2);
            first.InterestExpense = 12m;
            await db.SaveChangesAsync();

            var result = await LoanScheduleApplicationService.ApplyAsync(db, scenario.Id, Request(), Actor());

            Assert.False(result.Applied);
            Assert.Equal("financing_fields_already_populated", result.Error);
            Assert.Equal(0, await db.SecurityAuditEvents.CountAsync());
            Assert.Null((await db.Periods.AsNoTracking().SingleAsync(x => x.PeriodNumber == 1)).DebtDrawdown);
        }
    }

    [Fact]
    public async Task Refuses_capitalized_grace_until_accrued_interest_has_its_own_field()
    {
        var (connection, db, scenario) = await CreateAsync();
        await using (connection)
        await using (db)
        {
            var result = await LoanScheduleApplicationService.ApplyAsync(db, scenario.Id, Request(GraceInterestMode.Capitalize), Actor());
            Assert.False(result.Applied);
            Assert.Equal("capitalized_grace_requires_separate_accrued_interest_field", result.Error);
            Assert.Equal(0, await db.SecurityAuditEvents.CountAsync());
            Assert.All(await db.Periods.AsNoTracking().ToListAsync(), p => Assert.Null(p.DebtDrawdown));
        }
    }
}
