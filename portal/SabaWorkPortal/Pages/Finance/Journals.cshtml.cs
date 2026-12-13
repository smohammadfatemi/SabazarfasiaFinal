using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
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
public sealed class JournalsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions,
    FinanceJournalPostingService postingService) : PageModel
{
    [BindProperty] public JournalInput Input { get; set; } = new();
    public IReadOnlyList<FinanceJournal> Journals { get; private set; } = [];
    public IReadOnlyList<SelectListItem> PeriodOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AccountOptions { get; private set; } = [];

    public sealed class JournalInput
    {
        [Required, StringLength(40)] public string Number { get; set; } = "";
        [Required] public DateOnly JournalDate { get; set; } = PersianFiscalCalendar.Today(DateTime.UtcNow);
        [Range(1, int.MaxValue)] public int FiscalPeriodId { get; set; }
        [Required, StringLength(500)] public string Description { get; set; } = "";
        [Range(1, int.MaxValue)] public int DebitAccountId { get; set; }
        [Range(1, int.MaxValue)] public int CreditAccountId { get; set; }
        [Range(typeof(decimal), "0.0001", "999999999999999.9999")] public decimal Amount { get; set; }
    }

    private int RequireCompanyId() => companyScope.CompanyId is > 0 and int id
        ? id : throw new InvalidOperationException("شرکت فعال انتخاب نشده است.");

    private async Task<bool> CanAccessAsync(CancellationToken ct)
        => await menuPermissions.CanAccessAsync(User, "Finance", ct);

    private async Task LoadListsAsync(int companyId, CancellationToken ct)
    {
        PeriodOptions = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open)
            .OrderByDescending(x => x.StartDate)
            .Select(x => new SelectListItem(x.Name + " (" + x.Code + ")", x.Id.ToString()))
            .ToListAsync(ct);
        AccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(ct);
        Journals = await db.FinanceJournals.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(100)
            .ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var companyId = RequireCompanyId();
        await LoadListsAsync(companyId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateBalancedAsync(CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var companyId = RequireCompanyId();
        if (Input.DebitAccountId == Input.CreditAccountId)
            ModelState.AddModelError(nameof(Input.CreditAccountId), "حساب بدهکار و بستانکار باید متفاوت باشند.");

        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == Input.FiscalPeriodId && x.Status == FinancePeriodStatus.Open,
            cancellationToken);
        if (period is null || Input.JournalDate < period.StartDate || Input.JournalDate > period.EndDate)
            ModelState.AddModelError(nameof(Input.FiscalPeriodId), "تاریخ سند باید داخل یک دوره مالی باز باشد.");

        var accountIds = new[] { Input.DebitAccountId, Input.CreditAccountId }.Distinct().ToArray();
        var accounts = await db.FinanceAccounts.Where(x => x.CompanyId == companyId
            && accountIds.Contains(x.Id) && x.IsActive && x.IsPosting).Select(x => x.Id).ToListAsync(cancellationToken);
        if (accounts.Count != 2)
            ModelState.AddModelError(nameof(Input.DebitAccountId), "هر دو حساب باید فعال و از نوع قابل ثبت باشند.");

        var numberExists = await db.FinanceJournals.AnyAsync(
            x => x.CompanyId == companyId && x.Number == Input.Number.Trim(), cancellationToken);
        if (numberExists)
            ModelState.AddModelError(nameof(Input.Number), "شماره سند در این شرکت تکراری است.");

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(companyId, cancellationToken);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var journal = new FinanceJournal
        {
            CompanyId = companyId,
            Number = Input.Number.Trim(),
            JournalDate = Input.JournalDate,
            FiscalPeriodId = period!.Id,
            Description = Input.Description.Trim(),
            Status = FinanceJournalStatus.Draft,
            CreatedByUserId = userId,
            CreatedAtUtc = DateTime.UtcNow,
            TotalDebit = Input.Amount,
            TotalCredit = Input.Amount
        };
        db.FinanceJournals.Add(journal);
        await db.SaveChangesAsync(cancellationToken);

        db.FinanceJournalLines.AddRange(
            new FinanceJournalLine { CompanyId = companyId, JournalId = journal.Id, LineNumber = 1, AccountId = Input.DebitAccountId, Debit = Input.Amount, CurrencyCode = "IRR", ExchangeRate = 1m, Description = Input.Description.Trim() },
            new FinanceJournalLine { CompanyId = companyId, JournalId = journal.Id, LineNumber = 2, AccountId = Input.CreditAccountId, Credit = Input.Amount, CurrencyCode = "IRR", ExchangeRate = 1m, Description = Input.Description.Trim() });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceJournal), EntityId = journal.Id.ToString(),
            ActionKey = "DraftCreated", NewValue = $"Number={journal.Number};Amount={Input.Amount}",
            UserId = userId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        TempData["FinanceMessage"] = "سند پیش‌نویس متوازن با موفقیت ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSubmitAsync(int id, CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var companyId = RequireCompanyId();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var journal = await db.FinanceJournals.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, cancellationToken);
        if (journal is null) return NotFound();
        if (journal.Status != FinanceJournalStatus.Draft || journal.CreatedByUserId != userId)
            return BadRequest("فقط ایجادکننده می‌تواند پیش‌نویس خود را برای تأیید ارسال کند.");
        journal.Status = FinanceJournalStatus.Submitted;
        journal.SubmittedByUserId = userId;
        journal.SubmittedAtUtc = DateTime.UtcNow;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent { CompanyId = companyId, EntityType = nameof(FinanceJournal), EntityId = id.ToString(), ActionKey = "Submitted", UserId = userId!, OccurredAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var role = await menuPermissions.GetCurrentRoleAsync(User, cancellationToken);
        if (role is not ("SuperAdmin" or "CompanyAdmin" or "FinanceManager")) return Forbid();
        var companyId = RequireCompanyId();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var journal = await db.FinanceJournals.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, cancellationToken);
        if (journal is null) return NotFound();
        if (journal.Status != FinanceJournalStatus.Submitted || journal.CreatedByUserId == userId)
            return BadRequest("تأییدکننده باید با ایجادکننده سند متفاوت باشد و سند در انتظار تأیید باشد.");
        journal.Status = FinanceJournalStatus.Approved;
        journal.ApprovedByUserId = userId;
        journal.ApprovedAtUtc = DateTime.UtcNow;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent { CompanyId = companyId, EntityType = nameof(FinanceJournal), EntityId = id.ToString(), ActionKey = "Approved", UserId = userId!, OccurredAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostPostAsync(int id, CancellationToken cancellationToken)
    {
        if (!await CanAccessAsync(cancellationToken)) return Forbid();
        var role = await menuPermissions.GetCurrentRoleAsync(User, cancellationToken);
        if (role is not ("SuperAdmin" or "CompanyAdmin" or "FinanceManager")) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();
        await postingService.PostAsync(id, userId, cancellationToken);
        TempData["FinanceMessage"] = "سند پس از کنترل نهایی در دفتر کل قطعی شد.";
        return RedirectToPage();
    }
}
