using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.Companies;

[Authorize]
public class SelectModel(PortalDbContext db) : PageModel
{
    public sealed record CompanyOption(int Id, string Name, string Code);
    public IReadOnlyList<CompanyOption> Companies { get; private set; } = [];
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task OnGetAsync()
    {
        await LoadCompaniesAsync();
    }

    public async Task<IActionResult> OnPostAsync(int companyId, string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || companyId <= 0)
            return Forbid();

        var allowed = User.IsInRole("SuperAdmin")
            ? await db.Companies.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(c => c.Id == companyId && c.IsActive)
            : await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(m => m.UserId == userId
                    && m.CompanyId == companyId
                    && m.IsActive
                    && m.Company != null
                    && m.Company.IsActive);

        if (!allowed)
        {
            ModelState.AddModelError(string.Empty, "شما به این شرکت دسترسی فعال ندارید.");
            await LoadCompaniesAsync();
            return Page();
        }

        Response.Cookies.Append("ActiveCompany", companyId.ToString(), new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            IsEssential = true,
            MaxAge = TimeSpan.FromHours(8),
            Path = "/"
        });

        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToPage("/Index");
    }

    private async Task LoadCompaniesAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Companies = [];
            return;
        }

        if (User.IsInRole("SuperAdmin"))
        {
            Companies = await db.Companies.IgnoreQueryFilters().AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new CompanyOption(c.Id, c.Name, c.Code))
                .ToListAsync();
            return;
        }

        Companies = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.UserId == userId && m.IsActive && m.Company != null && m.Company.IsActive)
            .OrderBy(m => m.Company!.Name)
            .Select(m => new CompanyOption(m.CompanyId, m.Company!.Name, m.Company.Code))
            .ToListAsync();
    }
}
