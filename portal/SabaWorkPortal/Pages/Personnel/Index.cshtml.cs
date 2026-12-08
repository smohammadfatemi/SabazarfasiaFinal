using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<PersonnelRecord> People { get; private set; } = [];
    public bool CanManage { get; private set; }
    public int ActiveCount { get; private set; }
    public int OnLeaveCount { get; private set; }
    public int TerminatedCount { get; private set; }
    public int InactiveCount { get; private set; }

    [BindProperty] public string EmployeeNumber { get; set; } = "";
    [BindProperty] public string FirstName { get; set; } = "";
    [BindProperty] public string LastName { get; set; } = "";
    [BindProperty] public string Department { get; set; } = "";
    [BindProperty] public string PositionTitle { get; set; } = "";
    [BindProperty] public PersonnelEmploymentStatus EmploymentStatus { get; set; } = PersonnelEmploymentStatus.Active;
    [BindProperty] public DateOnly? HireDate { get; set; }
    [BindProperty] public string? WorkEmail { get; set; }
    [BindProperty] public string? WorkPhone { get; set; }
    [BindProperty] public string? Notes { get; set; }
    [BindProperty] public int EditId { get; set; }
    public string SearchTerm { get; private set; } = "";

    private async Task<string?> GetCompanyRoleAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return null;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.UserId == userId && x.CompanyId == companyId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private static bool IsManager(string? role) => role is "CompanyAdmin" or "HRManager";
    private bool IsSuperAdmin => User.IsInRole("SuperAdmin");

    private async Task LoadAsync(string? search = null)
    {
        CanManage = IsSuperAdmin || IsManager(await GetCompanyRoleAsync());
        SearchTerm = search?.Trim() ?? "";
        var query = db.Personnel.AsNoTracking();
        if (SearchTerm.Length > 0)
            query = query.Where(x => x.EmployeeNumber.Contains(SearchTerm)
                || x.FirstName.Contains(SearchTerm) || x.LastName.Contains(SearchTerm)
                || x.Department.Contains(SearchTerm));
        People = await query.OrderBy(x => x.LastName).ThenBy(x => x.FirstName).Take(250).ToListAsync();
        ActiveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Active);
        OnLeaveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.OnLeave);
        TerminatedCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Terminated);
        InactiveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Inactive);
    }

    public async Task<IActionResult> OnGetAsync(string? q, int? edit)
    {
        if (db.CurrentCompanyId is null || (!IsSuperAdmin && await GetCompanyRoleAsync() is null)) return Forbid();
        if (edit.HasValue)
        {
            if (!IsSuperAdmin && !IsManager(await GetCompanyRoleAsync())) return Forbid();
            var row = await db.Personnel.AsNoTracking().SingleOrDefaultAsync(x => x.Id == edit.Value);
            if (row is null) return NotFound();
            EditId = row.Id; EmployeeNumber = row.EmployeeNumber; FirstName = row.FirstName;
            LastName = row.LastName; Department = row.Department; PositionTitle = row.PositionTitle;
            EmploymentStatus = row.EmploymentStatus; HireDate = row.HireDate;
            WorkEmail = row.WorkEmail; WorkPhone = row.WorkPhone; Notes = row.Notes;
        }
        await LoadAsync(q);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var role = await GetCompanyRoleAsync();
        if (!IsSuperAdmin && !IsManager(role)) return Forbid();
        if (db.CurrentCompanyId is null) return Forbid();

        EmployeeNumber = (EmployeeNumber ?? "").Trim();
        FirstName = (FirstName ?? "").Trim();
        LastName = (LastName ?? "").Trim();
        Department = (Department ?? "").Trim();
        PositionTitle = (PositionTitle ?? "").Trim();
        WorkEmail = string.IsNullOrWhiteSpace(WorkEmail) ? null : WorkEmail.Trim();
        WorkPhone = string.IsNullOrWhiteSpace(WorkPhone) ? null : WorkPhone.Trim();
        Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();

        if (EmployeeNumber.Length is < 1 or > 32 || FirstName.Length is < 1 or > 80
            || LastName.Length is < 1 or > 80 || Department.Length > 100 || PositionTitle.Length > 100
            || WorkEmail?.Length > 160 || WorkPhone?.Length > 32 || Notes?.Length > 1000
            || !Enum.IsDefined(EmploymentStatus))
        {
            ModelState.AddModelError(string.Empty, "اطلاعات واردشده معتبر نیست یا از طول مجاز بیشتر است.");
            await LoadAsync();
            return Page();
        }

        var duplicate = await db.Personnel.AnyAsync(x => x.EmployeeNumber == EmployeeNumber && x.Id != EditId);
        if (duplicate)
        {
            ModelState.AddModelError(nameof(EmployeeNumber), "این شماره پرسنلی قبلاً ثبت شده است.");
            await LoadAsync();
            return Page();
        }

        PersonnelRecord entity;
        if (EditId > 0)
        {
            entity = await db.Personnel.SingleOrDefaultAsync(x => x.Id == EditId) ?? throw new InvalidOperationException("Personnel record not found.");
        }
        else
        {
            entity = new PersonnelRecord { CompanyId = db.CurrentCompanyId.Value, CreatedAtUtc = DateTime.UtcNow };
            db.Personnel.Add(entity);
        }

        entity.EmployeeNumber = EmployeeNumber; entity.FirstName = FirstName; entity.LastName = LastName;
        entity.Department = Department; entity.PositionTitle = PositionTitle;
        entity.EmploymentStatus = EmploymentStatus; entity.HireDate = HireDate;
        entity.WorkEmail = WorkEmail; entity.WorkPhone = WorkPhone; entity.Notes = Notes;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id)
    {
        var role = await GetCompanyRoleAsync();
        if (!IsSuperAdmin && !IsManager(role)) return Forbid();
        var entity = await db.Personnel.SingleOrDefaultAsync(x => x.Id == id);
        if (entity is null) return NotFound();
        entity.EmploymentStatus = PersonnelEmploymentStatus.Terminated;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToPage();
    }
}