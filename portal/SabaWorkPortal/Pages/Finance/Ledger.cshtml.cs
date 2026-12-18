using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class LedgerModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int AccountId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? DetailAccountId { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly FromDate { get; set; } = PersianFiscalCalendar.CurrentYear(DateTime.UtcNow).Start;

    [BindProperty(SupportsGet = true)]
    public DateOnly ToDate { get; set; } = PersianFiscalCalendar.Today(DateTime.UtcNow);

    public string AccountCode { get; private set; } = "";
    public string AccountName { get; private set; } = "";
    public decimal OpeningDebit { get; private set; }
    public decimal OpeningCredit { get; private set; }
    public decimal PeriodDebit { get; private set; }
    public decimal PeriodCredit { get; private set; }
    public decimal ClosingDebit { get; private set; }
    public decimal ClosingCredit { get; private set; }
    public IReadOnlyList<SelectListItem> AccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> DetailAccountOptions { get; private set; } = [];
    public string DetailAccountName { get; private set; } = string.Empty;
    public IReadOnlyList<LedgerEntryRow> Entries { get; private set; } = [];

    public sealed record LedgerEntryRow(
        DateOnly Date,
        string JournalNumber,
        string Description,
        decimal Debit,
        decimal Credit,
        decimal RunningDebit,
        decimal RunningCredit);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        var historicalAccountIds = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && journal.Status == FinanceJournalStatus.Posted
            select line.AccountId).Distinct().ToArrayAsync(cancellationToken);

        AccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsPosting
                && (x.IsActive || historicalAccountIds.Contains(x.Id)))
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(cancellationToken);

        DetailAccountOptions = await db.FinanceDetailAccounts.AsNoTracking()
 .Where(x => x.CompanyId == companyId && x.IsActive)
 .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + ((char)32) + ((char)45) + ((char)32) + x.Name, x.Id.ToString()))
 .ToListAsync(cancellationToken);

 if (FromDate > ToDate)
        {
            ModelState.AddModelError(nameof(FromDate), "تاریخ شروع نباید پس از تاریخ پایان باشد.");
            return Page();
        }

        if (AccountId <= 0 && !DetailAccountId.HasValue)
            return Page();

        if (AccountId > 0)
        {
            var account = await db.FinanceAccounts.AsNoTracking()
                .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == AccountId && x.IsPosting, cancellationToken);
            if (account is null) return NotFound();
            AccountCode = account.Code;
            AccountName = account.Name;
        }
        else
        {
            AccountCode = "\u0647\u0645\u0647 \u062D\u0633\u0627\u0628\u200C\u0647\u0627";
            AccountName = "\u06AF\u0631\u062F\u0634 \u062A\u0641\u0635\u06CC\u0644\u06CC";
        }
        if (DetailAccountId is int selectedDetailId)
        {
            var detail = await db.FinanceDetailAccounts.AsNoTracking().SingleOrDefaultAsync(
                x => x.CompanyId == companyId && x.Id == selectedDetailId && x.IsActive, cancellationToken);
            if (detail is null) return NotFound();
            DetailAccountName = detail.Code + " - " + detail.Name;
        }

        var openingNet = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && (AccountId <= 0 || line.AccountId == AccountId)
                && journal.CompanyId == companyId && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate < FromDate
 && (!DetailAccountId.HasValue || line.DetailAccountId == DetailAccountId.Value)
            select line.Debit - line.Credit).SumAsync(cancellationToken);

        OpeningDebit = Math.Max(0m, openingNet);
        OpeningCredit = Math.Max(0m, -openingNet);

        var movements = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && (AccountId <= 0 || line.AccountId == AccountId)
                && journal.CompanyId == companyId && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= FromDate && journal.JournalDate <= ToDate
 && (!DetailAccountId.HasValue || line.DetailAccountId == DetailAccountId.Value)
            orderby journal.JournalDate, journal.Number, line.LineNumber
            select new
            {
                journal.JournalDate,
                journal.Number,
                Description = line.Description ?? journal.Description,
                line.Debit,
                line.Credit
            }).ToListAsync(cancellationToken);

        var runningNet = openingNet;
        var rows = new List<LedgerEntryRow>(movements.Count);
        foreach (var movement in movements)
        {
            runningNet += movement.Debit - movement.Credit;
            rows.Add(new LedgerEntryRow(
                movement.JournalDate,
                movement.Number,
                movement.Description,
                movement.Debit,
                movement.Credit,
                Math.Max(0m, runningNet),
                Math.Max(0m, -runningNet)));
        }

        Entries = rows;
        PeriodDebit = rows.Sum(x => x.Debit);
        PeriodCredit = rows.Sum(x => x.Credit);
        ClosingDebit = Math.Max(0m, runningNet);
        ClosingCredit = Math.Max(0m, -runningNet);
        return Page();
    }
}
