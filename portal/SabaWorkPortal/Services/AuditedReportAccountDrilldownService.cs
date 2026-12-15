using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record AuditedAccountVoucherRow(
    string AccountCode,
    string AccountName,
    int SourceSanadNo,
    int SourceTransactionId,
    DateOnly JournalDate,
    DateOnly? SourceDate,
    string JournalNumber,
    string? Description,
    decimal Debit,
    decimal Credit,
    int LineCount,
    bool IsTechnicalClosing);

public sealed record AuditedAccountMovementSummary(
    string AccountCode,
    string AccountName,
    int VoucherCount,
    int LineCount,
    decimal Debit,
    decimal Credit,
    decimal CreditMinusDebit,
    decimal TechnicalClosingDebit,
    decimal TechnicalClosingCredit);

public sealed record AuditedReportAccountDrilldownResult(
    int FiscalYear,
    IReadOnlyList<AuditedAccountMovementSummary> Summaries,
    IReadOnlyList<AuditedAccountVoucherRow> Vouchers);

public static class AuditedReportAccountDrilldownService
{
    private static readonly string[] TrackedAccountCodes = ["411001", "412001", "412002", "551"];

    public static async Task<AuditedReportAccountDrilldownResult> GetAsync(
        PortalDbContext db, int companyId, int fiscalYear, CancellationToken ct)
    {
        if (companyId <= 0 || fiscalYear is < 1300 or > 1500)
            return new AuditedReportAccountDrilldownResult(fiscalYear, [], []);

        var calendar = new PersianCalendar();
        var fromDate = DateOnly.FromDateTime(calendar.ToDateTime(fiscalYear, 1, 1, 0, 0, 0, 0));
        var toDate = DateOnly.FromDateTime(calendar.ToDateTime(fiscalYear + 1, 1, 1, 0, 0, 0, 0).AddDays(-1));

        var technicalClosingIds = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
            join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && account.CompanyId == companyId && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= fromDate && journal.JournalDate <= toDate
                && (account.Code == "712" || account.Code == "713")
            select journal.Id)
            .Distinct().ToArrayAsync(ct);

        var raw = await (
            from sourceLine in db.FinanceTadbirJournalLineImports.AsNoTracking()
            join journalLine in db.FinanceJournalLines.AsNoTracking()
                on new { sourceLine.CompanyId, JournalLineId = sourceLine.JournalLineId }
                equals new { journalLine.CompanyId, JournalLineId = (long?)journalLine.Id }
            join sourceHeader in db.FinanceTadbirJournalImports.AsNoTracking()
                on new { sourceLine.CompanyId, sourceLine.SourceFiscalPeriodId, sourceLine.SourceTransactionId }
                equals new { sourceHeader.CompanyId, sourceHeader.SourceFiscalPeriodId, sourceHeader.SourceTransactionId }
            join journal in db.FinanceJournals.AsNoTracking()
                on new { sourceHeader.CompanyId, JournalId = sourceHeader.JournalId }
                equals new { journal.CompanyId, JournalId = (int?)journal.Id }
            join account in db.FinanceAccounts.AsNoTracking()
                on new { journalLine.CompanyId, AccountId = journalLine.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where sourceLine.CompanyId == companyId && sourceHeader.CompanyId == companyId
                && journal.CompanyId == companyId && account.CompanyId == companyId
                && sourceHeader.Status == FinanceTadbirLedgerImportStatus.Posted
                && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= fromDate && journal.JournalDate <= toDate
                && TrackedAccountCodes.Contains(account.Code)
            select new
            {
                AccountCode = account.Code, AccountName = account.Name,
                sourceHeader.SourceSanadNo, sourceHeader.SourceTransactionId, sourceHeader.SourceDate,
                JournalId = journal.Id, journal.JournalDate, journal.Number, journal.Description,
                sourceLine.OriginalDebit, sourceLine.OriginalCredit
            }).ToListAsync(ct);

        var grouped = raw.GroupBy(x => new
        {
            x.AccountCode, x.AccountName, x.SourceSanadNo, x.SourceTransactionId,
            x.SourceDate, x.JournalId, x.JournalDate, x.Number, x.Description
        }).Select(g => new AuditedAccountVoucherRow(
            g.Key.AccountCode, g.Key.AccountName, g.Key.SourceSanadNo, g.Key.SourceTransactionId,
            g.Key.JournalDate, g.Key.SourceDate, g.Key.Number, g.Key.Description,
            g.Sum(x => x.OriginalDebit), g.Sum(x => x.OriginalCredit), g.Count(),
            technicalClosingIds.Contains(g.Key.JournalId)))
          .ToArray();

        var summaries = grouped.GroupBy(x => new { x.AccountCode, x.AccountName })
            .OrderBy(x => x.Key.AccountCode)
            .Select(g => new AuditedAccountMovementSummary(
                g.Key.AccountCode, g.Key.AccountName, g.Count(), g.Sum(x => x.LineCount),
                g.Sum(x => x.Debit), g.Sum(x => x.Credit), g.Sum(x => x.Credit - x.Debit),
                g.Where(x => x.IsTechnicalClosing).Sum(x => x.Debit),
                g.Where(x => x.IsTechnicalClosing).Sum(x => x.Credit)))
            .ToArray();

        var vouchers = grouped
            .OrderByDescending(x => Math.Max(Math.Abs(x.Debit), Math.Abs(x.Credit)))
            .ThenBy(x => x.AccountCode)
            .Take(160)
            .ToArray();

        return new AuditedReportAccountDrilldownResult(fiscalYear, summaries, vouchers);
    }
}
