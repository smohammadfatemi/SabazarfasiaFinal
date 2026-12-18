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

        var selectedDetailIds = lines.Where(x => x.DetailAccountId.HasValue)
            .Select(x => x.DetailAccountId!.Value).Distinct().ToArray();
        if (selectedDetailIds.Length > 0)
        {
            var validDetails = await db.FinanceDetailAccounts.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.IsActive && !x.RequiresReview
                    && selectedDetailIds.Contains(x.Id))
                .Select(x => x.Id).ToListAsync(cancellationToken);
            if (validDetails.Count != selectedDetailIds.Length)
                throw new InvalidOperationException("The selected detail account is inactive or requires review.");
        }
        var detailMappings = await db.FinanceAccountDetailMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.FiscalPeriodId == journal.FiscalPeriodId
                && accountIds.Contains(x.AccountId))
            .ToListAsync(cancellationToken);
        foreach (var line in lines)
        {
            var allowed = detailMappings.Where(x => x.AccountId == line.AccountId).ToArray();
            if (allowed.Any(x => x.IsRequired) && line.DetailAccountId is null)
                throw new InvalidOperationException("A detail account is required for this general-ledger account in the selected fiscal period.");
            if (line.DetailAccountId is int detailId)
            {
                var selectedMapping = allowed.SingleOrDefault(x => x.DetailAccountId == detailId);
                if (selectedMapping is null)
                    throw new InvalidOperationException("The selected detail account is not permitted for this account and fiscal period.");
                if (selectedMapping.RequiresReview)
                    throw new InvalidOperationException("The selected account-detail mapping requires review and cannot be used for a new journal.");
            }
        }

        var debit = decimal.Round(lines.Sum(x => x.Debit), 4, MidpointRounding.AwayFromZero);
        var credit = decimal.Round(lines.Sum(x => x.Credit), 4, MidpointRounding.AwayFromZero);
        if (debit <= 0 || debit != credit)
            throw new InvalidOperationException("The journal is not balanced. Total debit must equal total credit and be greater than zero.");

        if (journal.SourceModule == "Finance" && journal.SourceDocumentType == "FixedAssetDepreciation")
        {
            if (!int.TryParse(journal.SourceDocumentId, out var assetId))
                throw new InvalidOperationException("The depreciation journal does not identify a valid fixed asset.");
            var asset = await db.FinanceFixedAssets.SingleOrDefaultAsync(
                x => x.CompanyId == companyId && x.Id == assetId && x.Status == FinanceAssetStatus.Active,
                cancellationToken)
                ?? throw new InvalidOperationException("The fixed asset linked to this depreciation journal is not active in the current company.");
            if (journal.JournalDate < asset.AcquisitionDate)
                throw new InvalidOperationException("Depreciation cannot be posted before the asset acquisition date.");
            if (lines.Count != 2
                || lines.Any(x => x.CurrencyCode != "IRR" || x.ExchangeRate != 1m
                    || x.ForeignDebit != 0m || x.ForeignCredit != 0m))
                throw new InvalidOperationException("A fixed-asset depreciation journal must contain exactly two IRR base-currency lines.");
            var expenseLine = lines.SingleOrDefault(x => x.AccountId == asset.DepreciationExpenseAccountId);
            var accumulatedLine = lines.SingleOrDefault(x => x.AccountId == asset.AccumulatedDepreciationAccountId);
            if (expenseLine is null || accumulatedLine is null
                || expenseLine.Debit <= 0m || expenseLine.Credit != 0m
                || accumulatedLine.Credit <= 0m || accumulatedLine.Debit != 0m
                || expenseLine.Debit != accumulatedLine.Credit
                || expenseLine.CostCenterId != asset.CostCenterId
                || accumulatedLine.CostCenterId != asset.CostCenterId)
                throw new InvalidOperationException("The depreciation journal must debit the asset's expense account and credit its accumulated-depreciation account for the same amount.");
            var remainingDepreciableAmount = asset.AcquisitionCost - asset.ResidualValue - asset.AccumulatedDepreciation;
            if (remainingDepreciableAmount <= 0m || accumulatedLine.Credit > remainingDepreciableAmount)
                throw new InvalidOperationException("The depreciation journal would exceed the asset's depreciable amount or residual value.");
            var previousAccumulated = asset.AccumulatedDepreciation;
            asset.AccumulatedDepreciation = decimal.Round(
                asset.AccumulatedDepreciation + accumulatedLine.Credit, 4, MidpointRounding.AwayFromZero);
            db.FinanceAuditEvents.Add(new FinanceAuditEvent
            {
                CompanyId = companyId, EntityType = nameof(FinanceFixedAsset), EntityId = asset.AssetCode,
                ActionKey = "DepreciationPosted",
                PreviousValue = previousAccumulated.ToString(System.Globalization.CultureInfo.InvariantCulture),
                NewValue = asset.AccumulatedDepreciation.ToString(System.Globalization.CultureInfo.InvariantCulture),
                UserId = userId, OccurredAtUtc = DateTime.UtcNow
            });
        }

        journal.TotalDebit = debit;
        journal.TotalCredit = credit;
        journal.Status = FinanceJournalStatus.Posted;
        journal.PostedByUserId = userId;
        journal.PostedAtUtc = DateTime.UtcNow;
        if (journal.ReversalOfJournalId is int originalJournalId) {
            var original = await db.FinanceJournals.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == originalJournalId, cancellationToken) ?? throw new InvalidOperationException("The original journal for this reversal was not found in the active company.");
            if (original.Status != FinanceJournalStatus.Posted) throw new InvalidOperationException("Only a currently posted original journal can be reversed.");
            var originalLines = await db.FinanceJournalLines
                .Where(x => x.CompanyId == companyId && x.JournalId == original.Id)
                .OrderBy(x => x.LineNumber).ToListAsync(cancellationToken);
            if (originalLines.Count != lines.Count || originalLines.Count < 2)
                throw new InvalidOperationException("A reversal must contain exactly the same number of lines as the original journal.");
            for (var index = 0; index < originalLines.Count; index++)
            {
                var sourceLine = originalLines[index];
                var reversalLine = lines[index];
                if (sourceLine.LineNumber != reversalLine.LineNumber
                    || sourceLine.AccountId != reversalLine.AccountId
                    || sourceLine.DetailAccountId != reversalLine.DetailAccountId
                    || sourceLine.Debit != reversalLine.Credit
                    || sourceLine.Credit != reversalLine.Debit
                    || sourceLine.CurrencyCode != reversalLine.CurrencyCode
                    || sourceLine.ExchangeRate != reversalLine.ExchangeRate
                    || sourceLine.ForeignDebit != reversalLine.ForeignCredit
                    || sourceLine.ForeignCredit != reversalLine.ForeignDebit
                    || sourceLine.CostCenterId != reversalLine.CostCenterId
                    || sourceLine.ProjectId != reversalLine.ProjectId
                    || sourceLine.CounterpartyCode != reversalLine.CounterpartyCode
                    || sourceLine.CounterpartyName != reversalLine.CounterpartyName
                    || sourceLine.DueDate != reversalLine.DueDate)
                    throw new InvalidOperationException("A reversal must exactly invert every original journal line.");
            }
            var duplicatePostedReversal = await db.FinanceJournals.AnyAsync(x => x.CompanyId == companyId && x.ReversalOfJournalId == originalJournalId && x.Id != journal.Id && x.Status == FinanceJournalStatus.Posted, cancellationToken);
            if (duplicatePostedReversal) throw new InvalidOperationException("A posted reversal already exists for the original journal.");
            original.Status = FinanceJournalStatus.Reversed;
            db.FinanceAuditEvents.Add(new FinanceAuditEvent { CompanyId = companyId, EntityType = nameof(FinanceJournal), EntityId = original.Id.ToString(), ActionKey = "ReversalPosted", PreviousValue = string.Concat("Status=Posted;ReversalJournalId=", journal.Id), NewValue = string.Concat("Status=Reversed;ReversalJournalId=", journal.Id), UserId = userId, OccurredAtUtc = DateTime.UtcNow });
        }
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
