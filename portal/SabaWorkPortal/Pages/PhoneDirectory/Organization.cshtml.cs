using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.PhoneDirectory;

[Authorize]
public sealed class OrganizationModel(PortalDbContext db) : PageModel
{
    public sealed record DirectoryPerson(int Id, string EmployeeNumber, string FullName,
        string Department, string PositionTitle, string? WorkPhone, string? WorkEmail);

    public IReadOnlyList<DirectoryPerson> People { get; private set; } = [];
    public IReadOnlyList<string> Departments { get; private set; } = [];
    public string SearchTerm { get; private set; } = "";
    public string DepartmentFilter { get; private set; } = "";
    public int TotalCount { get; private set; }
    public int DepartmentCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? q, string? department, CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var member = !string.IsNullOrWhiteSpace(userId) && await db.CompanyMemberships.IgnoreQueryFilters()
            .AsNoTracking().AnyAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct);
        if (!isSuperAdmin && !member) return Forbid();

        SearchTerm = (q ?? "").Trim();
        if (SearchTerm.Length > 80) SearchTerm = SearchTerm[..80];
        DepartmentFilter = (department ?? "").Trim();
        if (DepartmentFilter.Length > 100) DepartmentFilter = DepartmentFilter[..100];

        var baseQuery = db.Personnel.AsNoTracking()
            .Where(x => x.EmploymentStatus == PersonnelEmploymentStatus.Active
                || x.EmploymentStatus == PersonnelEmploymentStatus.OnLeave);
        Departments = await baseQuery.Where(x => x.Department != "")
            .Select(x => x.Department).Distinct().OrderBy(x => x).Take(100).ToListAsync(ct);
        DepartmentCount = Departments.Count;

        var query = baseQuery;
        if (DepartmentFilter.Length > 0)
            query = query.Where(x => x.Department == DepartmentFilter);
        if (SearchTerm.Length > 0)
            query = query.Where(x => x.EmployeeNumber.Contains(SearchTerm)
                || x.FirstName.Contains(SearchTerm) || x.LastName.Contains(SearchTerm)
                || x.Department.Contains(SearchTerm) || x.PositionTitle.Contains(SearchTerm)
                || (x.WorkPhone != null && x.WorkPhone.Contains(SearchTerm))
                || (x.WorkEmail != null && x.WorkEmail.Contains(SearchTerm)));
        TotalCount = await query.CountAsync(ct);
        People = await query.OrderBy(x => x.Department).ThenBy(x => x.LastName)
            .ThenBy(x => x.FirstName).Take(500)
            .Select(x => new DirectoryPerson(x.Id, x.EmployeeNumber,
                (x.FirstName + " " + x.LastName).Trim(), x.Department, x.PositionTitle,
                x.WorkPhone, x.WorkEmail)).ToListAsync(ct);
        ViewData["Title"] = "دفتر تلفن سازمان";
        return Page();
    }
}