using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceJournalPostingServiceTests
{
    private const int CompanyId = 41;

    [Fact]
    public async Task PostAsync_rejects_unbalanced_journal()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker", "checker",
            (1, 100m, 0m), (2, 0m, 90m));

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(journal.Id, "poster"));

        Assert.Equal(FinanceJournalStatus.Approved, (await db.FinanceJournals.SingleAsync(x => x.Id == journal.Id)).Status);
        Assert.Empty(await db.FinanceAuditEvents.Where(x => x.EntityId == journal.Id.ToString()).ToListAsync());
    }

    [Fact]
    public async Task PostAsync_rejects_same_user_as_creator_and_approver()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "same-user", "same-user",
            (1, 100m, 0m), (2, 0m, 100m));

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(journal.Id, "poster"));
        Assert.Equal(FinanceJournalStatus.Approved, (await db.FinanceJournals.SingleAsync(x => x.Id == journal.Id)).Status);
    }

    [Fact]
    public async Task PostAsync_posts_balanced_journal_and_records_audit()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker", "checker",
            (1, 125.50m, 0m), (2, 0m, 125.50m));

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));
        await service.PostAsync(journal.Id, "poster");

        var posted = await db.FinanceJournals.SingleAsync(x => x.Id == journal.Id);
        Assert.Equal(FinanceJournalStatus.Posted, posted.Status);
        Assert.Equal(125.50m, posted.TotalDebit);
        Assert.Equal(125.50m, posted.TotalCredit);
        Assert.Equal("poster", posted.PostedByUserId);
        Assert.NotNull(posted.PostedAtUtc);
        Assert.Contains(await db.FinanceAuditEvents.ToListAsync(),
            x => x.EntityId == journal.Id.ToString() && x.ActionKey == "Posted");
    }

    [Fact]
    public async Task PostAsync_reversal_marks_original_reversed_and_audits_both_journals()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var original = await SeedJournalAsync(db, FinanceJournalStatus.Posted, "maker", "checker",
            (1, 200m, 0m), (2, 0m, 200m));
        var reversal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker2", "checker2",
            (1, 0m, 200m), (2, 200m, 0m), reversalOfJournalId: original.Id);

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));
        await service.PostAsync(reversal.Id, "reversal-poster");

        Assert.Equal(FinanceJournalStatus.Reversed,
            (await db.FinanceJournals.SingleAsync(x => x.Id == original.Id)).Status);
        Assert.Equal(FinanceJournalStatus.Posted,
            (await db.FinanceJournals.SingleAsync(x => x.Id == reversal.Id)).Status);
        var audit = await db.FinanceAuditEvents.ToListAsync();
        Assert.Contains(audit, x => x.EntityId == original.Id.ToString() && x.ActionKey == "ReversalPosted");
        Assert.Contains(audit, x => x.EntityId == reversal.Id.ToString() && x.ActionKey == "Posted");
    }

    [Fact]
    public async Task Posted_journal_rejects_financial_field_mutation()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Posted, "maker", "checker",
            (1, 150m, 0m), (2, 0m, 150m));

        journal.Description = "tampered";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Posted_journal_rejects_reversed_status_without_posted_reversal_and_audit()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Posted, "maker", "checker",
            (1, 150m, 0m), (2, 0m, 150m));

        journal.Status = FinanceJournalStatus.Reversed;
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
    [Fact]
    public async Task PostAsync_rejects_reversal_that_does_not_exactly_invert_original_lines()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var original = await SeedJournalAsync(db, FinanceJournalStatus.Posted, "maker", "checker",
            (1, 200m, 0m), (2, 0m, 200m));
        var reversal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker2", "checker2",
            (1, 0m, 190m), (2, 190m, 0m), reversalOfJournalId: original.Id);

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(reversal.Id, "reversal-poster"));
        Assert.Equal(FinanceJournalStatus.Posted,
            (await db.FinanceJournals.SingleAsync(x => x.Id == original.Id)).Status);
        await db.Entry(reversal).ReloadAsync();
        Assert.Equal(FinanceJournalStatus.Approved,
            (await db.FinanceJournals.SingleAsync(x => x.Id == reversal.Id)).Status);
    }
    [Fact]
    public async Task PostAsync_rejects_journal_from_another_company()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var foreignJournal = new FinanceJournal
        {
            CompanyId = 42, Number = "FOREIGN-1", JournalDate = new DateOnly(2026, 12, 18),
            FiscalPeriodId = 1, Status = FinanceJournalStatus.Approved,
            CreatedByUserId = "maker", ApprovedByUserId = "checker",
            ApprovedAtUtc = DateTime.UtcNow, TotalDebit = 100m, TotalCredit = 100m
        };
        db.FinanceJournals.Add(foreignJournal);
        await db.SaveChangesAsync();

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(foreignJournal.Id, "poster"));
        Assert.Equal(FinanceJournalStatus.Approved, foreignJournal.Status);
    }

    [Fact]
    public async Task PostAsync_rejects_journal_in_closed_fiscal_period()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var period = await db.FinanceFiscalPeriods.SingleAsync(x => x.Id == 1);
        period.Status = FinancePeriodStatus.Closed;
        await db.SaveChangesAsync();
        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker", "checker",
            (1, 100m, 0m), (2, 0m, 100m));

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(journal.Id, "poster"));
        Assert.Equal(FinanceJournalStatus.Approved, journal.Status);
    }

    [Fact]
    public async Task PostAsync_rejects_second_posted_reversal_for_same_original()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        var original = await SeedJournalAsync(db, FinanceJournalStatus.Posted, "maker", "checker",
            (1, 100m, 0m), (2, 0m, 100m));
        await SeedJournalAsync(db, FinanceJournalStatus.Posted, "maker2", "checker2",
            (1, 0m, 100m), (2, 100m, 0m), reversalOfJournalId: original.Id);
        var candidate = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker3", "checker3",
            (1, 0m, 100m), (2, 100m, 0m), reversalOfJournalId: original.Id);

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(candidate.Id, "poster"));
        await db.Entry(candidate).ReloadAsync();
        Assert.Equal(FinanceJournalStatus.Approved, candidate.Status);
    }
    [Fact]
    public async Task PostAsync_rejects_review_only_account_detail_mapping()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        db.FinanceDetailAccounts.Add(new FinanceDetailAccount
        {
            Id = 901, CompanyId = CompanyId, Code = "TEST-DETAIL-REVIEW",
            Name = "Review only", Level = 1, IsActive = true
        });
        db.FinanceAccountDetailMappings.Add(new FinanceAccountDetailMapping
        {
            CompanyId = CompanyId, FiscalPeriodId = 1, AccountId = 1,
            DetailAccountId = 901, IsRequired = false, RequiresReview = true,
            ReviewNote = "Historical mapping awaiting review."
        });
        await db.SaveChangesAsync();

        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker", "checker",
            (1, 100m, 0m), (2, 0m, 100m));
        var firstLine = await db.FinanceJournalLines.SingleAsync(x => x.JournalId == journal.Id && x.LineNumber == 1);
        firstLine.DetailAccountId = 901;
        await db.SaveChangesAsync();

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(journal.Id, "poster"));
        Assert.Equal(FinanceJournalStatus.Approved,
            (await db.FinanceJournals.SingleAsync(x => x.Id == journal.Id)).Status);
    }

    [Fact]
    public async Task PostAsync_rejects_detail_account_marked_for_review()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        db.FinanceDetailAccounts.Add(new FinanceDetailAccount
        {
            Id = 902, CompanyId = CompanyId, Code = "TEST-DETAIL-ACCOUNT-REVIEW",
            Name = "Detail account awaiting review", Level = 1, IsActive = true, RequiresReview = true
        });
        db.FinanceAccountDetailMappings.Add(new FinanceAccountDetailMapping
        {
            CompanyId = CompanyId, FiscalPeriodId = 1, AccountId = 1,
            DetailAccountId = 902, IsRequired = false, RequiresReview = false
        });
        await db.SaveChangesAsync();

        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker", "checker",
            (1, 100m, 0m), (2, 0m, 100m));
        var firstLine = await db.FinanceJournalLines.SingleAsync(x => x.JournalId == journal.Id && x.LineNumber == 1);
        firstLine.DetailAccountId = 902;
        await db.SaveChangesAsync();

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(journal.Id, "poster"));
        Assert.Equal(FinanceJournalStatus.Approved,
            (await db.FinanceJournals.SingleAsync(x => x.Id == journal.Id)).Status);
    }
    [Fact]
    public async Task PostAsync_rejects_detail_without_account_period_mapping()
    {
        await using var db = CreateDb();
        await SeedBaseAsync(db);
        db.FinanceDetailAccounts.Add(new FinanceDetailAccount
        {
            Id = 903, CompanyId = CompanyId, Code = "TEST-DETAIL-UNMAPPED",
            Name = "Unmapped detail", Level = 1, IsActive = true
        });
        await db.SaveChangesAsync();

        var journal = await SeedJournalAsync(db, FinanceJournalStatus.Approved, "maker", "checker",
            (1, 100m, 0m), (2, 0m, 100m));
        var firstLine = await db.FinanceJournalLines.SingleAsync(x => x.JournalId == journal.Id && x.LineNumber == 1);
        firstLine.DetailAccountId = 903;
        await db.SaveChangesAsync();

        var service = new FinanceJournalPostingService(db, new TestCompanyScope(CompanyId));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PostAsync(journal.Id, "poster"));
        Assert.Equal(FinanceJournalStatus.Approved,
            (await db.FinanceJournals.SingleAsync(x => x.Id == journal.Id)).Status);
    }
    private static PortalDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase($"finance-journal-{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(CompanyId));
    }

    private static async Task SeedBaseAsync(PortalDbContext db)
    {
        db.FinanceFiscalPeriods.Add(new FinanceFiscalPeriod
        {
            Id = 1, CompanyId = CompanyId, Code = "1405", Name = "سال مالی ۱۴۰۵",
            StartDate = new DateOnly(2026, 3, 21), EndDate = new DateOnly(2027, 3, 20),
            Status = FinancePeriodStatus.Open
        });
        db.FinanceAccounts.AddRange(
            new FinanceAccount { Id = 1, CompanyId = CompanyId, Code = "1001", Name = "بانک", IsActive = true, IsPosting = true, AccountType = FinanceAccountType.Asset, Nature = FinanceAccountNature.Debit },
            new FinanceAccount { Id = 2, CompanyId = CompanyId, Code = "2001", Name = "بستانکاران", IsActive = true, IsPosting = true, AccountType = FinanceAccountType.Liability, Nature = FinanceAccountNature.Credit });
        await db.SaveChangesAsync();
    }

    private static async Task<FinanceJournal> SeedJournalAsync(
        PortalDbContext db,
        FinanceJournalStatus status,
        string creator,
        string approver,
        (int AccountId, decimal Debit, decimal Credit) first,
        (int AccountId, decimal Debit, decimal Credit) second,
        int? reversalOfJournalId = null)
    {
        var journal = new FinanceJournal
        {
            CompanyId = CompanyId,
            Number = $"JV-{Guid.NewGuid():N}"[..12],
            JournalDate = new DateOnly(2026, 12, 18),
            FiscalPeriodId = 1,
            Status = status,
            Description = "تست چرخه سند حسابداری",
            CreatedByUserId = creator,
            CreatedAtUtc = DateTime.UtcNow,
            ApprovedByUserId = approver,
            ApprovedAtUtc = DateTime.UtcNow,
            PostedByUserId = status == FinanceJournalStatus.Posted ? "prior-poster" : null,
            PostedAtUtc = status == FinanceJournalStatus.Posted ? DateTime.UtcNow : null,
            ReversalOfJournalId = reversalOfJournalId,
            TotalDebit = first.Debit + second.Debit,
            TotalCredit = first.Credit + second.Credit
        };
        db.FinanceJournals.Add(journal);
        await db.SaveChangesAsync();

        db.FinanceJournalLines.AddRange(
            new FinanceJournalLine
            {
                CompanyId = CompanyId, JournalId = journal.Id, LineNumber = 1,
                AccountId = first.AccountId, Debit = first.Debit, Credit = first.Credit,
                CurrencyCode = "IRR", ExchangeRate = 1m
            },
            new FinanceJournalLine
            {
                CompanyId = CompanyId, JournalId = journal.Id, LineNumber = 2,
                AccountId = second.AccountId, Debit = second.Debit, Credit = second.Credit,
                CurrencyCode = "IRR", ExchangeRate = 1m
            });
        await db.SaveChangesAsync();
        return journal;
    }

    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }
}
