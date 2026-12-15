using System.Data;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

/// <summary>Enforces double-entry posting invariants in one serializable transaction.</summary>
public sealed class FinanceJournalPostingService(PortalDbContext db, ICompanyScope companyScope)
{
    public async Task PostAsync(int journalId, string userId, CancellationToken cancellationToken = default)
    {
        var companyId = companyScope.CompanyId
            ?? throw new InvalidOperationException("An active company is required for financial posting.");
        if (companyId <= 0 || string.IsNullOrWhiteSpace(userId))
            throw new InvalidOperationException("A valid company and authenticated user are required.");

        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        var journal = await db.FinanceJournals.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == journalId, cancellationToken)
            ?? throw new InvalidOperationException("Journal was not found in the active company.");

        if (journal.Status != FinanceJournalStatus.Approved || journal.PostedAtUtc is not null)
            throw new InvalidOperationException("Only an approved, not-yet-posted journal can be posted.");
        if (string.IsNullOrWhiteSpace(journal.ApprovedByUserId) || journal.ApprovedByUserId == journal.CreatedByUserId)
            throw new InvalidOperationException("A journal must be approved by a different user before posting.");

        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == journal.FiscalPeriodId, cancellationToken)
            ?? throw new InvalidOperationException("The fiscal period does not exist in the active company.");
        if (period.Status != FinancePeriodStatus.Open
            || journal.JournalDate < period.StartDate || journal.JournalDate > period.EndDate)
            throw new InvalidOperationException("The journal date is outside an open fiscal period.");

        var lines = await db.FinanceJournalLines.Where(
            x => x.CompanyId == companyId && x.JournalId == journal.Id)
            .OrderBy(x => x.LineNumber).ToListAsync(cancellationToken);
        if (lines.Count < 2)
            throw new InvalidOperationException("A journal requires at least two lines.");
        if (lines.Any(x => x.Debit < 0 || x.Credit < 0 || (x.Debit > 0 && x.Credit > 0)
            || (x.Debit == 0 && x.Credit == 0) || x.ExchangeRate <= 0
            || x.ForeignDebit < 0 || x.ForeignCredit < 0
            || (x.ForeignDebit > 0 && x.ForeignCredit > 0)))
            throw new InvalidOperationException("Journal lines contain invalid debit/credit or currency values.");
        if (lines.GroupBy(x => x.LineNumber).Any(g => g.Count() > 1))
            throw new InvalidOperationException("Journal line numbers must be unique.");

        var accountIds = lines.Select(x => x.AccountId).Distinct().ToArray();
        var validAccounts = await db.FinanceAccounts.CountAsync(
            x => x.CompanyId == companyId && accountIds.Contains(x.Id) && x.IsActive && x.IsPosting,
            cancellationToken);
        if (validAccounts != accountIds.Length)
            throw new InvalidOperationException("Every journal line must use an active posting account in the active company.");

        var debit = decimal.Round(lines.Sum(x => x.Debit), 4, MidpointRounding.AwayFromZero);
        var credit = decimal.Round(lines.Sum(x => x.Credit), 4, MidpointRounding.AwayFromZero);
        if (debit <= 0 || debit != credit)
            throw new InvalidOperationException("The journal is not balanced. Total debit must equal total credit and be greater than zero.");

        journal.TotalDebit = debit;
        journal.TotalCredit = credit;
        journal.Status = FinanceJournalStatus.Posted;
        journal.PostedByUserId = userId;
        journal.PostedAtUtc = DateTime.UtcNow;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceJournal),
            EntityId = journal.Id.ToString(), ActionKey = "Posted",
            NewValue = $"Number={journal.Number};Debit={debit};Credit={credit}",
            UserId = userId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);
    }
}
