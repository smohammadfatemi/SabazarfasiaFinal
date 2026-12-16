using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.PhoneDirectory;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record ContactRow(int Id, string EmployeeNumber, string FullName, string Department,
        string Position, string? WorkPhone, string? MobilePhone, string? WorkEmail, bool IsActive);

    public IReadOnlyList<ContactRow> Contacts { get; private set; } = [];
    public string SearchTerm { get; private set; } = "";
    public string? DepartmentFilter { get; private set; }
    public IReadOnlyList<string> Departments { get; private set; } = [];
    public bool CanManage { get; private set; }
    public int TotalCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? q, string? department)
    {
        if (db.CurrentCompanyId is null) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == userId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
        if (!User.IsInRole("SuperAdmin") && role is null) return Forbid();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "HRManager";

        SearchTerm = (q ?? "").Trim();
        DepartmentFilter = string.IsNullOrWhiteSpace(department) ? null : department.Trim();
        var query = db.Personnel.AsNoTracking()
            .Where(x => x.EmploymentStatus != PersonnelEmploymentStatus.Terminated);
        if (SearchTerm.Length > 0)
            query = query.Where(x => x.FirstName.Contains(SearchTerm) || x.LastName.Contains(SearchTerm)
                || x.EmployeeNumber.Contains(SearchTerm) || x.Department.Contains(SearchTerm)
                || x.PositionTitle.Contains(SearchTerm) || (x.WorkPhone != null && x.WorkPhone.Contains(SearchTerm))
                || (x.MobilePhone != null && x.MobilePhone.Contains(SearchTerm)) || (x.WorkEmail != null && x.WorkEmail.Contains(SearchTerm)));
        if (DepartmentFilter is not null) query = query.Where(x => x.Department == DepartmentFilter);
        TotalCount = await query.CountAsync();
        Departments = await db.Personnel.AsNoTracking()
            .Where(x => x.EmploymentStatus != PersonnelEmploymentStatus.Terminated && x.Department != "")
            .Select(x => x.Department).Distinct().OrderBy(x => x).Take(100).ToListAsync();
        Contacts = await query.OrderBy(x => x.Department).ThenBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Take(300).Select(x => new ContactRow(x.Id, x.EmployeeNumber, x.FirstName + " " + x.LastName,
                x.Department, x.PositionTitle, x.WorkPhone, x.MobilePhone, x.WorkEmail,
                x.EmploymentStatus == PersonnelEmploymentStatus.Active)).ToListAsync();
        ViewData["Title"] = "دفتر تلفن سازمان";
        return Page();
    }
}