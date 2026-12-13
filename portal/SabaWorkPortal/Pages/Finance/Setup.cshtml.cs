using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class SetupModel(PortalDbContext db, ICompanyScope companyScope, MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public PeriodInput Period { get; set; } = new();
    [BindProperty] public AccountInput Account { get; set; } = new();
    [BindProperty] public CostCenterInput CostCenter { get; set; } = new();

    public IReadOnlyList<FinanceFiscalPeriod> Periods { get; private set; } = [];
    public IReadOnlyList<FinanceAccount> Accounts { get; private set; } = [];
    public IReadOnlyList<FinanceCostCenter> CostCenters { get; private set; } = [];

    public sealed class PeriodInput
    {
        [Required, StringLength(20)] public string Code { get; set; } = "";
        [Required, StringLength(100)] public string Name { get; set; } = "";
        [Required] public DateOnly StartDate { get; set; } = PersianFiscalCalendar.CurrentYear(DateTime.UtcNow).Start;
        [Required] public DateOnly EndDate { get; set; } = PersianFiscalCalendar.CurrentYear(DateTime.UtcNow).End;
    }
    public sealed class AccountInput
    {
        [Required, StringLength(40)] public string Code { get; set; } = "";
        [Required, StringLength(200)] public string Name { get; set; } = "";
        public FinanceAccountType AccountType { get; set; } = FinanceAccountType.Asset;
        public FinanceAccountNature Nature { get; set; } = FinanceAccountNature.Debit;
        public int? ParentAccountId { get; set; }
        public bool IsPosting { get; set; }
    }
    public sealed class CostCenterInput
    {
        [Required, StringLength(32)] public string Code { get; set; } = "";
        [Required, StringLength(160)] public string Name { get; set; } = "";
        public int? ParentCostCenterId { get; set; }
    }

    private int CompanyId => companyScope.CompanyId is int id && id > 0
        ? id : throw new InvalidOperationException("ابتدا شرکت فعال را انتخاب کنید.");

    private async Task<bool> CanAccessAsync(CancellationToken ct)
        => await menuPermissions.CanAccessAsync(User, "Finance", ct);

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var role = await menuPermissions.GetCurrentRoleAsync(User, ct);
        return role is "CompanyAdmin" or "FinanceManager";
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var companyId = CompanyId;
        Periods = await db.FinanceFiscalPeriods.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.StartDate).ToListAsync(ct);
        Accounts = await db.FinanceAccounts.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code).ToListAsync(ct);
        CostCenters = await db.FinanceCostCenters.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code).ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await CanAccessAsync(ct)) return Forbid();
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreatePeriodAsync(CancellationToken ct)
    {
        if (!await CanAccessAsync(ct)) return Forbid();
        if (!await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        if (Period.EndDate < Period.StartDate)
            ModelState.AddModelError("Period.EndDate", "تاریخ پایان باید بعد از تاریخ شروع باشد.");
        if (await db.FinanceFiscalPeriods.AnyAsync(x => x.CompanyId == companyId && x.Code == Period.Code.Trim(), ct))
            ModelState.AddModelError("Period.Code", "کد دوره مالی تکراری است.");
        if (await db.FinanceFiscalPeriods.AnyAsync(x => x.CompanyId == companyId
            && x.StartDate <= Period.EndDate && x.EndDate >= Period.StartDate, ct))
            ModelState.AddModelError("Period.StartDate", "بازه دوره مالی با یک دوره موجود هم‌پوشانی دارد.");
        if (!ModelState.IsValid) { await LoadAsync(ct); return Page(); }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        db.FinanceFiscalPeriods.Add(new FinanceFiscalPeriod
        {
            CompanyId = companyId, Code = Period.Code.Trim(), Name = Period.Name.Trim(),
            StartDate = Period.StartDate, EndDate = Period.EndDate, Status = FinancePeriodStatus.Open
        });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceFiscalPeriod), EntityId = Period.Code.Trim(),
            ActionKey = "Created", NewValue = $"{Period.StartDate:yyyy-MM-dd}..{Period.EndDate:yyyy-MM-dd}",
            UserId = userId!, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceMessage"] = "دوره مالی ایجاد شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateAccountAsync(CancellationToken ct)
    {
        if (!await CanAccessAsync(ct)) return Forbid();
        if (!await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        if (await db.FinanceAccounts.AnyAsync(x => x.CompanyId == companyId && x.Code == Account.Code.Trim(), ct))
            ModelState.AddModelError("Account.Code", "کد حساب تکراری است.");

        FinanceAccount? parent = null;
        if (Account.ParentAccountId is int parentId)
        {
            parent = await db.FinanceAccounts.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == parentId, ct);
            if (parent is null || parent.IsPosting)
                ModelState.AddModelError("Account.ParentAccountId", "حساب بالادست باید وجود داشته و غیرقابل ثبت باشد.");
        }
        if (!ModelState.IsValid) { await LoadAsync(ct); return Page(); }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        db.FinanceAccounts.Add(new FinanceAccount
        {
            CompanyId = companyId, Code = Account.Code.Trim(), Name = Account.Name.Trim(),
            AccountType = Account.AccountType, Nature = Account.Nature,
            ParentAccountId = parent?.Id, Level = parent is null ? 1 : parent.Level + 1,
            IsPosting = Account.IsPosting, IsActive = true, CreatedAtUtc = DateTime.UtcNow
        });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceAccount), EntityId = Account.Code.Trim(),
            ActionKey = "Created", NewValue = $"Type={Account.AccountType};Nature={Account.Nature};Posting={Account.IsPosting}",
            UserId = userId!, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceMessage"] = "حساب به کدینگ مالی اضافه شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateCostCenterAsync(CancellationToken ct)
    {
        if (!await CanAccessAsync(ct)) return Forbid();
        if (!await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        if (await db.FinanceCostCenters.AnyAsync(x => x.CompanyId == companyId && x.Code == CostCenter.Code.Trim(), ct))
            ModelState.AddModelError("CostCenter.Code", "کد مرکز هزینه تکراری است.");
        if (CostCenter.ParentCostCenterId is int parentId
            && !await db.FinanceCostCenters.AnyAsync(x => x.CompanyId == companyId && x.Id == parentId && x.IsActive, ct))
            ModelState.AddModelError("CostCenter.ParentCostCenterId", "مرکز هزینه بالادست معتبر نیست.");
        if (!ModelState.IsValid) { await LoadAsync(ct); return Page(); }

        db.FinanceCostCenters.Add(new FinanceCostCenter
        {
            CompanyId = companyId, Code = CostCenter.Code.Trim(), Name = CostCenter.Name.Trim(),
            ParentCostCenterId = CostCenter.ParentCostCenterId, IsActive = true
        });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceCostCenter), EntityId = CostCenter.Code.Trim(),
            ActionKey = "Created", NewValue = CostCenter.Name.Trim(),
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceMessage"] = "مرکز هزینه ایجاد شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateAccountAsync(
        int id, string name, string? description, bool isActive, CancellationToken ct)
    {
        if (!await CanAccessAsync(ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        var account = await db.FinanceAccounts.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (account is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
        {
            TempData["FinanceError"] = "عنوان حساب الزامی و حداکثر ۲۰۰ نویسه است.";
            return RedirectToPage();
        }
        if (!isActive && await db.FinanceAccounts.AnyAsync(x => x.CompanyId == companyId && x.ParentAccountId == id && x.IsActive, ct))
        {
            TempData["FinanceError"] = "ابتدا حساب‌های فرزند فعال را تعیین تکلیف کنید.";
            return RedirectToPage();
        }
        var previous = $"{account.Name}|{account.IsActive}|{account.Description}";
        account.Name = name.Trim();
        account.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        account.IsActive = isActive;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceAccount), EntityId = account.Id.ToString(),
            ActionKey = "Updated", PreviousValue = previous,
            NewValue = $"{account.Name}|{account.IsActive}|{account.Description}",
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceMessage"] = "اطلاعات حساب به‌روزرسانی شد؛ کد و سوابق ثبت‌شده حفظ شدند.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateCostCenterAsync(
        int id, string name, bool isActive, CancellationToken ct)
    {
        if (!await CanAccessAsync(ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        var center = await db.FinanceCostCenters.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (center is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 160)
        {
            TempData["FinanceError"] = "عنوان مرکز هزینه الزامی و حداکثر ۱۶۰ نویسه است.";
            return RedirectToPage();
        }
        if (!isActive && await db.FinanceCostCenters.AnyAsync(x => x.CompanyId == companyId && x.ParentCostCenterId == id && x.IsActive, ct))
        {
            TempData["FinanceError"] = "ابتدا مراکز هزینه فرزند فعال را تعیین تکلیف کنید.";
            return RedirectToPage();
        }
        var previous = $"{center.Name}|{center.IsActive}";
        center.Name = name.Trim();
        center.IsActive = isActive;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceCostCenter), EntityId = center.Id.ToString(),
            ActionKey = "Updated", PreviousValue = previous,
            NewValue = $"{center.Name}|{center.IsActive}",
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceMessage"] = "مرکز هزینه به‌روزرسانی شد؛ سوابق قبلی حفظ شدند.";
        return RedirectToPage();
    }
}
