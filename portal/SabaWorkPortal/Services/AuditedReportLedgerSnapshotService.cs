using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class AuditedReportLedgerSnapshotService
{
    public static async Task<AuditedFinancialFigureSet?> GetAsync(
        PortalDbContext db,
        int companyId,
        int fiscalYear,
        CancellationToken ct)
    {
        if (companyId <= 0 || fiscalYear is < 1300 or > 1500) return null;

        var calendar = new PersianCalendar();
        var fromDate = DateOnly.FromDateTime(calendar.ToDateTime(fiscalYear, 1, 1, 0, 0, 0, 0));
        var toDate = DateOnly.FromDateTime(calendar.ToDateTime(fiscalYear + 1, 1, 1, 0, 0, 0, 0).AddDays(-1));

        // Materialize IDs only for the small account-catalog lookup. Keep a correlated
        // SQL subquery for the large ledger movement query to avoid thousands of IN parameters.
        var usedAccountIdsQuery =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted && journal.JournalDate <= toDate
            select line.AccountId;
        var usedAccountIds = await usedAccountIdsQuery.Distinct().ToArrayAsync(ct);

        var accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPosting &&
                (x.IsActive || usedAccountIds.Contains(x.Id)))
            .OrderBy(x => x.Code).ToListAsync(ct);
        if (accounts.Count == 0) return null;

        var mappings = await db.FinanceAccountAnalysisMappings.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.EffectiveFrom <= toDate &&
                (x.EffectiveTo == null || x.EffectiveTo >= fromDate))
            .OrderBy(x => x.AccountId).ThenByDescending(x => x.EffectiveFrom).ToListAsync(ct);
        var activeMappings = mappings
            .GroupBy(x => new { x.AccountId, x.Role })
            .ToDictionary(x => x.Key, x => x.OrderByDescending(m => m.EffectiveFrom).First());

        var accountIds = usedAccountIdsQuery.Distinct();
        var posted =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && accountIds.Contains(line.AccountId) && journal.JournalDate <= toDate
            select new { JournalId = journal.Id, line.AccountId, journal.JournalDate, line.Debit, line.Credit };

        // Tadbir uses 711 for annual opening vouchers and 712/713 for technical
        // closing vouchers. Because prior fiscal-year activity is already included
        // in the cumulative ledger, later 711 opening vouchers would duplicate the
        // carried-forward balances. Keep only the earliest opening voucher.
        var openingJournalRows =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && account.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && account.AccountType == FinanceAccountType.Memorandum && account.Code == "711"
            select new { JournalId = journal.Id, journal.JournalDate };

        var firstOpeningDate = await openingJournalRows
            .Select(x => x.JournalDate)
            .OrderBy(x => x)
            .FirstOrDefaultAsync(ct);
        var subsequentOpeningJournalIds = openingJournalRows
            .Where(x => x.JournalDate > firstOpeningDate)
            .Select(x => x.JournalId).Distinct();

        // Both 712 (balance-sheet close) and 713 (P&L close) are technical
        // vouchers. Neither belongs in the statement snapshot. Current-year net
        // income remains visible in P&L and is included in equity separately below.
        var closingJournalIds =
            (from line in db.FinanceJournalLines.AsNoTracking()
             join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
             where line.CompanyId == companyId && account.CompanyId == companyId
                && account.AccountType == FinanceAccountType.Memorandum
                && (account.Code == "712" || account.Code == "713")
             select line.JournalId).Distinct();

        var statementPosted = posted
            .Where(x => !closingJournalIds.Contains(x.JournalId))
            .Where(x => !subsequentOpeningJournalIds.Contains(x.JournalId));
        var incomePosted = statementPosted
            .Where(x => !openingJournalRows.Select(o => o.JournalId).Contains(x.JournalId));

        var movements = await statementPosted
            .GroupBy(x => new { x.AccountId, IsOpening = x.JournalDate < fromDate })
            .Select(g => new
            {
                g.Key.AccountId,
                g.Key.IsOpening,
                Debit = g.Sum(x => x.Debit),
                Credit = g.Sum(x => x.Credit)
            }).ToListAsync(ct);
        var periodMovements = await incomePosted.Where(x => x.JournalDate >= fromDate)
            .GroupBy(x => x.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(ct);

        var accountById = accounts.ToDictionary(x => x.Id);
        decimal Signed(int accountId, decimal debit, decimal credit)
        {
            var account = accountById[accountId];
            return account.Nature == FinanceAccountNature.Debit ? debit - credit : credit - debit;
        }

        var availableAccountIds = accountById.Keys.ToHashSet();
        int[] MappedAccountIds(FinanceAnalysisRole role) => activeMappings.Values
            .Where(m => m.Role == role && availableAccountIds.Contains(m.AccountId))
            .Select(m => m.AccountId).Distinct().ToArray();
        var openingByAccount = movements.Where(x => x.IsOpening)
            .ToDictionary(x => x.AccountId, x => (x.Debit, x.Credit));
        var inPeriodByAccount = movements.Where(x => !x.IsOpening)
            .ToDictionary(x => x.AccountId, x => (x.Debit, x.Credit));

        decimal AccountBalance(int accountId, bool closing)
        {
            var opening = openingByAccount.GetValueOrDefault(accountId);
            var inPeriod = inPeriodByAccount.GetValueOrDefault(accountId);
            return Signed(accountId,
                opening.Debit + (closing ? inPeriod.Debit : 0m),
                opening.Credit + (closing ? inPeriod.Credit : 0m));
        }

        decimal PositiveBalance(FinanceAnalysisRole role) =>
            MappedAccountIds(role).Sum(id => Math.Max(0m, AccountBalance(id, true)));
        decimal NegativeBalance(FinanceAnalysisRole role) =>
            MappedAccountIds(role).Sum(id => Math.Max(0m, -AccountBalance(id, true)));
        decimal Period(FinanceAnalysisRole role)
        {
            var ids = MappedAccountIds(role).ToHashSet();
            return periodMovements.Where(m => ids.Contains(m.AccountId))
                .Sum(m => Signed(m.AccountId, m.Debit, m.Credit));
        }

        var openingMovements = movements.Where(x => x.IsOpening)
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var closingPeriodData = movements.Where(x => !x.IsOpening)
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var incomePeriodData = periodMovements
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var cumulativeData = openingMovements.Concat(closingPeriodData).ToArray();

        var balanceSheet = FinanceStatementCalculator.Calculate(accounts, cumulativeData, incomePeriodData);
        var incomeStatement = FinanceStatementCalculator.Calculate(accounts, cumulativeData, incomePeriodData);
        var currentAssets = PositiveBalance(FinanceAnalysisRole.CurrentAsset) +
            NegativeBalance(FinanceAnalysisRole.CurrentLiability);
        var currentLiabilities = PositiveBalance(FinanceAnalysisRole.CurrentLiability) +
            NegativeBalance(FinanceAnalysisRole.CurrentAsset);
        var netSales = Period(FinanceAnalysisRole.NetSales);
        var cogs = Period(FinanceAnalysisRole.CostOfGoodsSold);
        var grossProfit = netSales - cogs;
        var operatingProfit = grossProfit - Period(FinanceAnalysisRole.OperatingExpenses);

        return new AuditedFinancialFigureSet(
            balanceSheet.TotalAssets,
            balanceSheet.TotalAssets - currentAssets,
            currentAssets,
            balanceSheet.TotalLiabilities,
            currentLiabilities,
            // The statement's equity must include any cumulative P&L that has not
            // yet been closed into retained earnings. The calculator exposes this
            // amount separately; omitting it creates a false balance-sheet variance.
            balanceSheet.TotalEquity + balanceSheet.CumulativeNetIncome,
            netSales,
            cogs,
            grossProfit,
            operatingProfit,
            incomeStatement.NetProfit);
    }

    public static async Task<FinanceStatementResult?> GetStatementResultAsync(
        PortalDbContext db,
        int companyId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken ct)
    {
        if (companyId <= 0 || fromDate > toDate) return null;

        // Materialize IDs only for the small account-catalog lookup. Keep a correlated
        // SQL subquery for the large ledger movement query to avoid thousands of IN parameters.
        var usedAccountIdsQuery =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted && journal.JournalDate <= toDate
            select line.AccountId;
        var usedAccountIds = await usedAccountIdsQuery.Distinct().ToArrayAsync(ct);

        var accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPosting &&
                (x.IsActive || usedAccountIds.Contains(x.Id)))
            .OrderBy(x => x.Code).ToListAsync(ct);
        if (accounts.Count == 0) return null;

        var posted =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && usedAccountIdsQuery.Distinct().Contains(line.AccountId) && journal.JournalDate <= toDate
            select new { JournalId = journal.Id, line.AccountId, journal.JournalDate, line.Debit, line.Credit };

        // Exclude repeated annual opening vouchers (711) and technical closing
        // vouchers (712/713), exactly as the executive dashboard snapshot does.
        var openingJournalRows =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && account.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
                && account.AccountType == FinanceAccountType.Memorandum && account.Code == "711"
            select new { JournalId = journal.Id, journal.JournalDate };

        var firstOpeningDate = await openingJournalRows
            .Select(x => x.JournalDate).OrderBy(x => x).FirstOrDefaultAsync(ct);
        var subsequentOpeningJournalIds = openingJournalRows
            .Where(x => x.JournalDate > firstOpeningDate)
            .Select(x => x.JournalId).Distinct();

        var openingJournalIds = openingJournalRows.Select(x => x.JournalId).Distinct();
        var closingJournalIds =
            (from line in db.FinanceJournalLines.AsNoTracking()
             join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
             where line.CompanyId == companyId && account.CompanyId == companyId
                && account.AccountType == FinanceAccountType.Memorandum
                && (account.Code == "712" || account.Code == "713")
             select line.JournalId).Distinct();

        var statementPosted = posted
            .Where(x => !closingJournalIds.Contains(x.JournalId))
            .Where(x => !subsequentOpeningJournalIds.Contains(x.JournalId));
        var incomePosted = statementPosted
            .Where(x => !openingJournalIds.Contains(x.JournalId));

        var movements = await statementPosted
            .GroupBy(x => new { x.AccountId, IsOpening = x.JournalDate < fromDate })
            .Select(g => new
            {
                g.Key.AccountId,
                g.Key.IsOpening,
                Debit = g.Sum(x => x.Debit),
                Credit = g.Sum(x => x.Credit)
            }).ToListAsync(ct);
        var periodMovements = await incomePosted.Where(x => x.JournalDate >= fromDate)
            .GroupBy(x => x.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToListAsync(ct);

        var openingData = movements.Where(x => x.IsOpening)
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var closingPeriodData = movements.Where(x => !x.IsOpening)
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();
        var incomePeriodData = periodMovements
            .Select(x => new FinanceTrialBalanceMovement(x.AccountId, x.Debit, x.Credit)).ToArray();

        return FinanceStatementCalculator.Calculate(
            accounts, openingData.Concat(closingPeriodData), incomePeriodData);
    }

}
