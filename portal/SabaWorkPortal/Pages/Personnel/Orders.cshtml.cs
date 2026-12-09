using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class OrdersModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<PersonnelRecord> People { get; private set; } = [];
    public IReadOnlyList<PersonnelEmploymentOrder> Orders { get; private set; } = [];
    public int? SelectedPersonId { get; private set; }
    public bool CanManage { get; private set; }

    [BindProperty] public int PersonnelId { get; set; }
    [BindProperty] public string OrderNumber { get; set; } = "";
    [BindProperty] public DateOnly IssueDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [BindProperty] public DateOnly EffectiveDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [BindProperty] public string Department { get; set; } = "";
    [BindProperty] public string PositionTitle { get; set; } = "";
    [BindProperty] public string? JobTitle { get; set; }
    [BindProperty] public string? EmploymentType { get; set; }
    [BindProperty] public string? Notes { get; set; }

    private async Task<string?> RoleAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || db.CurrentCompanyId is not int companyId) return null;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private async Task<bool> AccessAsync()
    {
        if (db.CurrentCompanyId is null) return false;
        var role = await RoleAsync();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "HRManager";
        return CanManage;
    }

    private async Task LoadAsync(int? personId)
    {
        People = await db.Personnel.AsNoTracking()
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName).Take(500).ToListAsync();
        SelectedPersonId = personId;
        var query = db.PersonnelEmploymentOrders.AsNoTracking();
        if (personId.HasValue) query = query.Where(x => x.PersonnelId == personId.Value);
        Orders = await query.OrderByDescending(x => x.EffectiveDate).ThenByDescending(x => x.Id)
            .Take(300).ToListAsync();
    }

    public async Task<IActionResult> OnGetAsync(int? personnelId)
    {
        if (!await AccessAsync()) return Forbid();
        await LoadAsync(personnelId);
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (!await AccessAsync()) return Forbid();
        OrderNumber = (OrderNumber ?? "").Trim();
        Department = (Department ?? "").Trim();
        PositionTitle = (PositionTitle ?? "").Trim();
        JobTitle = string.IsNullOrWhiteSpace(JobTitle) ? null : JobTitle.Trim();
        EmploymentType = string.IsNullOrWhiteSpace(EmploymentType) ? null : EmploymentType.Trim();
        Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();
        var personExists = await db.Personnel.AnyAsync(x => x.Id == PersonnelId);
        if (!personExists || OrderNumber.Length is < 1 or > 40 || Department.Length is < 1 or > 100
            || PositionTitle.Length is < 1 or > 100 || JobTitle?.Length > 100
            || EmploymentType?.Length > 80 || Notes?.Length > 1000 || EffectiveDate < IssueDate)
        {
            ModelState.AddModelError(string.Empty, "اطلاعات حکم معتبر نیست؛ پرسنل، شماره حکم، واحد، سمت و تاریخ‌ها را بررسی کنید.");
            await LoadAsync(PersonnelId > 0 ? PersonnelId : null);
            return Page();
        }

        db.PersonnelEmploymentOrders.Add(new PersonnelEmploymentOrder
        {
            CompanyId = db.CurrentCompanyId!.Value,
            PersonnelId = PersonnelId,
            OrderNumber = OrderNumber,
            IssueDate = IssueDate,
            EffectiveDate = EffectiveDate,
            Department = Department,
            PositionTitle = PositionTitle,
            JobTitle = JobTitle,
            EmploymentType = EmploymentType,
            Notes = Notes,
            CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { personnelId = PersonnelId });
    }
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]