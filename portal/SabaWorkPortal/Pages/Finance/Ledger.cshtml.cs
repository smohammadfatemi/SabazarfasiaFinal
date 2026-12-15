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

        if (FromDate > ToDate)
        {
            ModelState.AddModelError(nameof(FromDate), "تاریخ شروع نباید پس از تاریخ پایان باشد.");
            return Page();
        }

        if (AccountId <= 0)
            return Page();

        var account = await db.FinanceAccounts.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == AccountId && x.IsPosting, cancellationToken);
        if (account is null)
            return NotFound();

        AccountCode = account.Code;
        AccountName = account.Name;

        var openingNet = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && line.AccountId == AccountId
                && journal.CompanyId == companyId && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate < FromDate
            select line.Debit - line.Credit).SumAsync(cancellationToken);

        OpeningDebit = Math.Max(0m, openingNet);
        OpeningCredit = Math.Max(0m, -openingNet);

        var movements = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            where line.CompanyId == companyId && line.AccountId == AccountId
                && journal.CompanyId == companyId && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= FromDate && journal.JournalDate <= ToDate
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
