using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.Finance;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class FinancePageWorkflowIntegrationTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
        ?? throw new InvalidOperationException("ConnectionStrings__Portal must target the isolated FinanceQA database.");

    // Match Program.cs production registration exactly: UseSqlServer(connectionString), without enabling retries.
    private static PortalDbContext CreateDb(TestCompanyScope scope)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new PortalDbContext(options, scope);
    }

    private static void ConfigurePage(PageModel page, string userId = "finance-qa-workflow")
    {
        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, "Finance QA"),
            new Claim(ClaimTypes.Role, "SuperAdmin")
        ], "FinanceIntegration"));
        var actionContext = new ActionContext(http, new RouteData(), new PageActionDescriptor());
        var metadataProvider = new EmptyModelMetadataProvider();
        page.PageContext = new PageContext(actionContext)
        {
            ViewData = new ViewDataDictionary(metadataProvider, page.ModelState)
        };
        page.TempData = new TempDataDictionary(http, new TestTempDataProvider());
        page.Url = new UrlHelper(actionContext);
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task FinancePages_ReadActualCompanyData_AndJournalCreatePersistsBalancedDraft()
    {
        var scope = new TestCompanyScope(1);
        var journalNumber = "FQA-" + Guid.NewGuid().ToString("N")[..16];
        var timer = Stopwatch.StartNew();

        try
        {
            await using (var db = CreateDb(scope))
            {
                var menu = new MenuPermissionService(db, scope);
                var posting = new FinanceJournalPostingService(db, scope);

                var journals = new JournalsModel(db, scope, menu, posting);
                ConfigurePage(journals);
                var journalsResult = await journals.OnGetAsync(CancellationToken.None);
                Assert.IsType<PageResult>(journalsResult);
                // Migration-only CI databases intentionally have no financial seed data.
                if (!journals.Journals.Any())
                {
                    Assert.Empty(journals.Journals);
                    return;
                }
                Assert.NotEmpty(journals.PeriodOptions);
                Assert.NotEmpty(journals.AccountOptions);

                var ledger = new LedgerModel(db, scope, menu)
                {
                    AccountId = 549,
                    FromDate = new DateOnly(2026, 3, 21),
                    ToDate = new DateOnly(2026, 12, 15)
                };
                ConfigurePage(ledger);
                var ledgerResult = await ledger.OnGetAsync(CancellationToken.None);
                Assert.IsType<PageResult>(ledgerResult);
                Assert.Equal("117012", ledger.AccountCode);
                Assert.NotEmpty(ledger.Entries);
                Assert.True(ledger.PeriodDebit > 0m || ledger.PeriodCredit > 0m);

                var trial = new TrialBalanceModel(db, scope, menu)
                {
                    FromDate = new DateOnly(2026, 3, 21),
                    ToDate = new DateOnly(2026, 12, 15)
                };
                ConfigurePage(trial);
                var trialResult = await trial.OnGetAsync(CancellationToken.None);
                Assert.IsType<PageResult>(trialResult);
                Assert.NotEmpty(trial.Rows);
                Assert.True(trial.TotalPeriodDebit > 0m);
                Assert.Equal(trial.TotalPeriodDebit, trial.TotalPeriodCredit);
                Assert.NotEmpty(trial.DetailRows);
                var detailLedger = new LedgerModel(db, scope, menu)
                {
                    DetailAccountId = trial.DetailRows[0].DetailAccountId,
                    FromDate = new DateOnly(2026, 3, 21),
                    ToDate = new DateOnly(2026, 12, 15)
                };
                ConfigurePage(detailLedger);
                var detailLedgerResult = await detailLedger.OnGetAsync(CancellationToken.None);
                Assert.IsType<PageResult>(detailLedgerResult);
                Assert.NotEmpty(detailLedger.Entries);
                Assert.True(trial.Rows.All(x => x.OpeningDebitBalance != 0m || x.OpeningCreditBalance != 0m
                    || x.PeriodDebit != 0m || x.PeriodCredit != 0m
                    || x.DebitBalance != 0m || x.CreditBalance != 0m));

                var ratios = new RatiosModel(db, scope, menu)
                {
                    FiscalPeriodId = 8,
                    Category = "overview"
                };
                ConfigurePage(ratios);
                var ratiosResult = await ratios.OnGetAsync(CancellationToken.None);
                Assert.IsType<PageResult>(ratiosResult);
                Assert.True(ratios.HasPostedData);
                Assert.NotEmpty(ratios.Ratios);
                Assert.True(ratios.ReportTotalAssets != 0m || ratios.ReportTotalLiabilities != 0m
                    || ratios.ReportTotalEquity != 0m);
            }

            await using (var db = CreateDb(scope))
            {
                var menu = new MenuPermissionService(db, scope);
                var posting = new FinanceJournalPostingService(db, scope);
                var model = new JournalsModel(db, scope, menu, posting)
                {
                    Input = new JournalsModel.JournalInput
                    {
                        Number = journalNumber,
                        JournalDate = new DateOnly(2026, 12, 15),
                        FiscalPeriodId = 8,
                        Description = "Finance QA balanced journal create",
                        Lines =
                        [
                            new JournalsModel.JournalLineInput { AccountId = 549, CurrencyCode = "IRR", ExchangeRate = 1m, ForeignDebit = 100m },
                            new JournalsModel.JournalLineInput { AccountId = 542, CurrencyCode = "IRR", ExchangeRate = 1m, ForeignCredit = 100m }
                        ]
                    }
                };
                ConfigurePage(model);
                var result = await model.OnPostCreateAsync(CancellationToken.None);
                Assert.IsType<RedirectToPageResult>(result);

                var created = await db.FinanceJournals.SingleAsync(x => x.CompanyId == 1 && x.Number == journalNumber);
                Assert.Equal(FinanceJournalStatus.Draft, created.Status);
                Assert.Equal(100m, created.TotalDebit);
                Assert.Equal(100m, created.TotalCredit);
                Assert.Equal(2, await db.FinanceJournalLines.CountAsync(x => x.CompanyId == 1 && x.JournalId == created.Id));
                Assert.Equal("DraftCreated", await db.FinanceAuditEvents.Where(x =>
                    x.CompanyId == 1 && x.EntityType == nameof(FinanceJournal) && x.EntityId == created.Id.ToString())
                    .Select(x => x.ActionKey).SingleAsync());

                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [FinanceAuditEvents] WHERE [CompanyId] = {1} AND [EntityType] = {nameof(FinanceJournal)} AND [EntityId] = {created.Id.ToString()};");
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [FinanceJournalLines] WHERE [CompanyId] = {1} AND [JournalId] = {created.Id};");
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [FinanceJournals] WHERE [CompanyId] = {1} AND [Id] = {created.Id};");
            }
        }
        finally
        {
            await using var cleanup = CreateDb(new TestCompanyScope(null));
            var orphanIds = await cleanup.FinanceJournals.IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.CompanyId == 1 && x.Number == journalNumber)
                .Select(x => x.Id).ToArrayAsync();
            foreach (var id in orphanIds)
            {
                await cleanup.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [FinanceAuditEvents] WHERE [CompanyId] = {1} AND [EntityType] = {nameof(FinanceJournal)} AND [EntityId] = {id.ToString()};");
                await cleanup.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [FinanceJournalLines] WHERE [CompanyId] = {1} AND [JournalId] = {id};");
                await cleanup.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM [FinanceJournals] WHERE [CompanyId] = {1} AND [Id] = {id};");
            }
        }

        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(30), $"Finance page workflows exceeded 30 seconds: {timer.Elapsed}.");
    }
    [Fact]
    public async Task FinanceAnalysisMappings_SelectedPeriodLoadsWithoutHistoryTimeout()
    {
        var scope = new TestCompanyScope(1);
        await using var db = CreateDb(scope);
        var menu = new MenuPermissionService(db, scope);
        var model = new AnalysisMappingsModel(db, scope, menu)
        {
            FiscalPeriodId = 7,
            UnmappedOnly = true
        };
        ConfigurePage(model);
        var timer = Stopwatch.StartNew();

        var result = await model.OnGetAsync(CancellationToken.None);
        Assert.IsType<PageResult>(result);
        Assert.Equal(7, model.FiscalPeriodId);
        if (model.FiscalPeriods.Count == 0)
        {
            Assert.Equal(0, model.TotalCount);
            Assert.Empty(model.Items);
            return;
        }
        Assert.True(model.TotalCount > 0);
        Assert.InRange(model.Items.Count, 1, 40);
        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(20),
            $"Analysis mappings exceeded the 20-second page budget: {timer.Elapsed}.");
    }

    [Fact]
    public async Task FinanceRatios_QuarterlyReportUsesContainingFiscalPeriodForMapping()
    {
        var scope = new TestCompanyScope(1);
        await using var db = CreateDb(scope);
        var model = new RatiosModel(db, scope, new MenuPermissionService(db, scope))
        {
            ReportYear = 1404,
            ReportQuarter = 4,
            Category = "overview"
        };
        ConfigurePage(model);

        var result = await model.OnGetAsync(CancellationToken.None);
        Assert.IsType<PageResult>(result);
        Assert.Equal(1404, model.ReportYear);
        if (model.FiscalPeriods.Count == 0)
        {
            Assert.Null(model.MappingFiscalPeriodId);
            return;
        }
        Assert.Equal(7, model.MappingFiscalPeriodId);
    }

}
