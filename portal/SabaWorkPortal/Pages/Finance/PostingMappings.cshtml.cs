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
public sealed class PostingMappingsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    private static readonly FinanceAnalysisRole[] ControlRoles =
    [
        FinanceAnalysisRole.PayablesControl,
        FinanceAnalysisRole.InventoryControl,
        FinanceAnalysisRole.OperatingExpensesControl,
        FinanceAnalysisRole.InputTaxControl
    ];

    public sealed record MappingRow(
        FinanceAnalysisRole Role,
        string RoleLabel,
        int ActiveMappingCount,
        string AccountLabel,
        string? Note);

    [BindProperty(SupportsGet = true)]
    public int? FiscalPeriodId { get; set; }

    [BindProperty]
    public FinanceAnalysisRole SelectedRole { get; set; } = FinanceAnalysisRole.PayablesControl;

    [BindProperty]
    public int AccountId { get; set; }

    [BindProperty, System.ComponentModel.DataAnnotations.MaxLength(500)]
    public string? Note { get; set; }

    public IReadOnlyList<SelectListItem> FiscalPeriodOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> RoleOptions { get; } = ControlRoles
        .Select(role => new SelectListItem(RoleLabelFor(role), ((int)role).ToString()))
        .ToArray();
    public IReadOnlyList<MappingRow> Mappings { get; private set; } = [];
    public DateOnly? SelectedPeriodStartDate { get; private set; }
    public string? SelectedPeriodLabel { get; private set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct))
            return false;

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return false;

        if (User.IsInRole("SuperAdmin"))
            return true;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
            x.CompanyId == companyId && x.UserId == userId && x.IsActive &&
            (x.Role == "CompanyAdmin" || x.Role == "FinanceManager"), ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await CanManageAsync(ct))
            return Forbid();

        Notice = TempData["PostingMappingsNotice"] as string;
        Error = TempData["PostingMappingsError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken ct)
    {
        if (!await CanManageAsync(ct))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        if (!ControlRoles.Contains(SelectedRole) || AccountId <= 0)
            return Fail("نقش حساب کنترلی یا حساب انتخاب‌شده معتبر نیست.");

        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == FiscalPeriodId &&
            x.Status == FinancePeriodStatus.Open, ct);
        if (period is null)
            return Fail("برای ثبت نگاشت، یک دوره مالی باز و معتبر انتخاب کنید.");

        var account = await db.FinanceAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == AccountId && x.IsActive && x.IsPosting, ct);
        if (account is null)
            return Fail("فقط حساب فعال و ثبت‌پذیر از شرکت جاری قابل انتخاب است.");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Forbid();

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);

        var effective = await db.FinanceAccountAnalysisMappings
            .Where(x => x.CompanyId == companyId && x.Role == SelectedRole &&
                x.EffectiveFrom <= period.StartDate &&
                (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= period.StartDate))
            .ToListAsync(ct);

        var exact = effective.Where(x => x.EffectiveFrom == period.StartDate).ToList();
        if (exact.Count > 1)
            return await FailInTransactionAsync("برای این نقش در ابتدای دوره چند نگاشت هم‌زمان وجود دارد؛ ابتدا مغایرت نگاشت‌ها باید رفع شود.", tx);

        foreach (var previous in effective.Where(x => x.EffectiveFrom < period.StartDate))
        {
            previous.EffectiveTo = period.StartDate.AddDays(-1);
            previous.UpdatedByUserId = userId;
            previous.UpdatedAtUtc = DateTime.UtcNow;
        }

        var next = await db.FinanceAccountAnalysisMappings
            .Where(x => x.CompanyId == companyId && x.Role == SelectedRole &&
                x.EffectiveFrom > period.StartDate)
            .OrderBy(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(ct);
        var effectiveTo = next is null ? (DateOnly?)null : next.EffectiveFrom.AddDays(-1);
        var cleanNote = string.IsNullOrWhiteSpace(Note) ? null : Note.Trim();

        if (exact.Count == 1)
        {
            var existing = exact[0];
            existing.AccountId = account.Id;
            existing.EffectiveTo = effectiveTo;
            existing.Note = cleanNote;
            existing.UpdatedByUserId = userId;
            existing.UpdatedAtUtc = DateTime.UtcNow;
        }
        else
        {
            db.FinanceAccountAnalysisMappings.Add(new FinanceAccountAnalysisMapping
            {
                CompanyId = companyId,
                AccountId = account.Id,
                Role = SelectedRole,
                EffectiveFrom = period.StartDate,
                EffectiveTo = effectiveTo,
                Note = cleanNote,
                CreatedByUserId = userId,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId,
            EntityType = "FinancePostingAccountMapping",
            EntityId = $"{(int)SelectedRole}:{period.StartDate:yyyyMMdd}",
            ActionKey = exact.Count == 1 ? "Update" : "Create",
            NewValue = $"Role={SelectedRole};Account={account.Code};EffectiveFrom={period.StartDate:yyyy-MM-dd};Note={cleanNote}",
            UserId = userId,
            OccurredAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        TempData["PostingMappingsNotice"] = $"حساب کنترلی «{RoleLabelFor(SelectedRole)}» برای دوره {period.Code} روی حساب {account.Code} ثبت شد.";
        return RedirectToPage(new { FiscalPeriodId = period.Id });
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return;

        var periods = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open)
            .OrderByDescending(x => x.StartDate)
            .Select(x => new { x.Id, x.Code, x.Name, x.StartDate })
            .ToListAsync(ct);

        FiscalPeriodOptions = periods.Select(x =>
            new SelectListItem($"{x.Name} ({x.Code})", x.Id.ToString())).ToArray();

        var period = periods.FirstOrDefault(x => x.Id == FiscalPeriodId) ?? periods.FirstOrDefault();
        if (period is null)
            return;

        FiscalPeriodId = period.Id;
        SelectedPeriodStartDate = period.StartDate;
        SelectedPeriodLabel = $"{period.Name} ({period.Code})";

        AccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(ct);

        var active = await (
            from mapping in db.FinanceAccountAnalysisMappings.AsNoTracking()
            join account in db.FinanceAccounts.AsNoTracking()
                on new { mapping.CompanyId, mapping.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where mapping.CompanyId == companyId &&
                ControlRoles.Contains(mapping.Role) &&
                mapping.EffectiveFrom <= period.StartDate &&
                (!mapping.EffectiveTo.HasValue || mapping.EffectiveTo.Value >= period.StartDate)
            select new { mapping.Role, mapping.Note, account.Code, account.Name }
        ).ToListAsync(ct);

        Mappings = ControlRoles.Select(role =>
        {
            var matches = active.Where(x => x.Role == role).ToArray();
            var label = matches.Length switch
            {
                0 => "تنظیم نشده",
                1 => matches[0].Code + " - " + matches[0].Name,
                _ => $"مغایرت: {matches.Length} نگاشت هم‌زمان"
            };
            return new MappingRow(role, RoleLabelFor(role), matches.Length, label,
                matches.Length == 1 ? matches[0].Note : null);
        }).ToArray();
    }

    private IActionResult Fail(string message)
    {
        TempData["PostingMappingsError"] = message;
        return RedirectToPage(new { FiscalPeriodId });
    }

    private async Task<IActionResult> FailInTransactionAsync(
        string message,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction)
    {
        await transaction.RollbackAsync();
        return Fail(message);
    }

    private static string RoleLabelFor(FinanceAnalysisRole role) => role switch
    {
        FinanceAnalysisRole.PayablesControl => "حساب کنترل پرداختنی تأمین‌کنندگان",
        FinanceAnalysisRole.InventoryControl => "حساب کنترل موجودی خرید",
        FinanceAnalysisRole.OperatingExpensesControl => "حساب کنترل هزینه خدمات خرید",
        FinanceAnalysisRole.InputTaxControl => "حساب کنترل مالیات خرید",
        _ => "نقش نامعتبر"
    };
}
