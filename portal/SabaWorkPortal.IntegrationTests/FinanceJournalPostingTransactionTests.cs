using System.Data;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class FinanceJournalPostingTransactionTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
        ?? throw new InvalidOperationException("ConnectionStrings__Portal must point to the disposable SQL Server integration database.");

    private static int NewCompanyId() => RandomNumberGenerator.GetInt32(1_000_000, 2_000_000_000);

    private static PortalDbContext CreateContext(int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.EnableRetryOnFailure())
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task PostingService_JoinsOuterTransactionAndRollsBackJournalAndAuditTogether()
    {
        var companyId = NewCompanyId();
        var creator = "integration-journal-creator";
        var approver = "integration-journal-approver";
        var poster = "integration-journal-poster";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var suffix = Guid.NewGuid().ToString("N");
        var periodId = 0;
        var journalId = 0;

        try
        {
            await using (var setup = CreateContext(companyId))
            {
                var period = new FinanceFiscalPeriod
                {
                    CompanyId = companyId,
                    Code = $"IT-{suffix[..12]}",
                    Name = "Integration posting period",
                    StartDate = today.AddDays(-10),
                    EndDate = today.AddDays(10),
                    Status = FinancePeriodStatus.Open
                };
                var debitAccount = new FinanceAccount
                {
                    CompanyId = companyId,
                    Code = $"ITD-{suffix[..12]}",
                    Name = "Integration debit account",
                    AccountType = FinanceAccountType.Asset,
                    Nature = FinanceAccountNature.Debit,
                    IsPosting = true,
                    IsActive = true
                };
                var creditAccount = new FinanceAccount
                {
                    CompanyId = companyId,
                    Code = $"ITC-{suffix[..12]}",
                    Name = "Integration credit account",
                    AccountType = FinanceAccountType.Liability,
                    Nature = FinanceAccountNature.Credit,
                    IsPosting = true,
                    IsActive = true
                };
                setup.FinanceFiscalPeriods.Add(period);
                setup.FinanceAccounts.AddRange(debitAccount, creditAccount);
                await setup.SaveChangesAsync();

                var journal = new FinanceJournal
                {
                    CompanyId = companyId,
                    Number = $"IT-JRN-{suffix[..16]}",
                    JournalDate = today,
                    FiscalPeriodId = period.Id,
                    Status = FinanceJournalStatus.Approved,
                    Description = "Integration test balanced journal",
                    SourceModule = "IntegrationTest",
                    CreatedByUserId = creator,
                    CreatedAtUtc = DateTime.UtcNow,
                    SubmittedByUserId = creator,
                    SubmittedAtUtc = DateTime.UtcNow,
                    ApprovedByUserId = approver,
                    ApprovedAtUtc = DateTime.UtcNow
                };
                setup.FinanceJournals.Add(journal);
                await setup.SaveChangesAsync();
                setup.FinanceJournalLines.AddRange(
                    new FinanceJournalLine
                    {
                        CompanyId = companyId, JournalId = journal.Id, LineNumber = 1,
                        AccountId = debitAccount.Id, Description = "Debit",
                        Debit = 1250m, Credit = 0m, CurrencyCode = "IRR",
                        ExchangeRate = 1m, ForeignDebit = 1250m, ForeignCredit = 0m
                    },
                    new FinanceJournalLine
                    {
                        CompanyId = companyId, JournalId = journal.Id, LineNumber = 2,
                        AccountId = creditAccount.Id, Description = "Credit",
                        Debit = 0m, Credit = 1250m, CurrencyCode = "IRR",
                        ExchangeRate = 1m, ForeignDebit = 0m, ForeignCredit = 1250m
                    });
                await setup.SaveChangesAsync();
                periodId = period.Id;
                journalId = journal.Id;
            }

            await using (var postingDb = CreateContext(companyId))
            {
                var service = new FinanceJournalPostingService(postingDb, new TestCompanyScope(companyId));
                await using var outer = await postingDb.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                await service.PostAsync(journalId, poster);

                Assert.NotNull(postingDb.Database.CurrentTransaction);
                Assert.Equal(FinanceJournalStatus.Posted,
                    await postingDb.FinanceJournals.Where(x => x.CompanyId == companyId && x.Id == journalId)
                        .Select(x => x.Status).SingleAsync());
                Assert.Single(await postingDb.FinanceAuditEvents.Where(x =>
                    x.CompanyId == companyId && x.EntityType == nameof(FinanceJournal)
                    && x.EntityId == journalId.ToString() && x.ActionKey == "Posted").ToListAsync());

                await outer.RollbackAsync();
            }

            await using (var verifyRollback = CreateContext(companyId))
            {
                Assert.Equal(FinanceJournalStatus.Approved,
                    await verifyRollback.FinanceJournals.Where(x => x.CompanyId == companyId && x.Id == journalId)
                        .Select(x => x.Status).SingleAsync());
                Assert.Empty(await verifyRollback.FinanceAuditEvents.Where(x =>
                    x.CompanyId == companyId && x.EntityType == nameof(FinanceJournal)
                    && x.EntityId == journalId.ToString()).ToListAsync());
            }

            await using (var postingDb = CreateContext(companyId))
            {
                var service = new FinanceJournalPostingService(postingDb, new TestCompanyScope(companyId));
                await service.PostAsync(journalId, poster);
                var posted = await postingDb.FinanceJournals.AsNoTracking()
                    .SingleAsync(x => x.CompanyId == companyId && x.Id == journalId);
                Assert.Equal(FinanceJournalStatus.Posted, posted.Status);
                Assert.Equal(1250m, posted.TotalDebit);
                Assert.Equal(1250m, posted.TotalCredit);
                Assert.Equal(poster, posted.PostedByUserId);
            }
        }
        finally
        {
            await using var cleanup = CreateContext(null);
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [FinanceAuditEvents] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [FinanceJournalLines] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [FinanceJournals] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [FinanceAccounts] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [FinanceFiscalPeriods] WHERE [CompanyId] = {companyId};");
        }
    }
}
