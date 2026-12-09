using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.SuperAdmin;

[Authorize(Roles = "SuperAdmin")]
public sealed class CompaniesModel(
    PortalDbContext db,
    UserManager<PortalUser> userManager,
    ILogger<CompaniesModel> logger) : PageModel
{
    public sealed record CompanyRow(int Id, string Name, string Code, bool IsActive, DateTime SupportStartedAtUtc, DateTime SupportEndsAtUtc);
    public IReadOnlyList<CompanyRow> Companies { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty, Required, StringLength(200, MinimumLength = 2)]
    public string CompanyName { get; set; } = "";

    [BindProperty, Required, StringLength(40, MinimumLength = 2)]
    public string CompanyCode { get; set; } = "";

    [BindProperty, Required, EmailAddress]
    public string InitialAdminEmail { get; set; } = "";

    public async Task OnGetAsync()
    {
        Notice = TempData["CompanyAdminNotice"] as string;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        var name = CompanyName.Trim();
        var code = CompanyCode.Trim().ToUpperInvariant();
        if (code.Any(ch => !(char.IsAsciiLetterOrDigit(ch) || ch == '-')))
            ModelState.AddModelError(nameof(CompanyCode), "کد شرکت فقط می‌تواند شامل حروف انگلیسی، عدد و خط تیره باشد.");

        var admin = await userManager.FindByEmailAsync(InitialAdminEmail.Trim());
        if (admin is null)
            ModelState.AddModelError(nameof(InitialAdminEmail), "حساب کاربری مدیر اولیه وجود ندارد؛ ابتدا حساب او را در سامانه ایجاد کنید.");
        else if ((await userManager.GetRolesAsync(admin)).Contains("SuperAdmin", StringComparer.Ordinal))
            ModelState.AddModelError(nameof(InitialAdminEmail), "برای مدیر اولیه شرکت، یک حساب مستقل از مدیرکل سامانه انتخاب کنید.");

        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        var duplicate = await db.Companies.IgnoreQueryFilters().AnyAsync(c => c.Code == code);
        if (duplicate)
        {
            ModelState.AddModelError(nameof(CompanyCode), "این کد شرکت قبلاً ثبت شده است.");
            await LoadAsync();
            return Page();
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.UtcNow;
            var company = new Company { Name = name, Code = code, IsActive = true };
            db.Companies.Add(company);
            db.Entry(company).Property<DateTime>("SupportStartedAtUtc").CurrentValue = now;
            db.Entry(company).Property<DateTime>("SupportEndsAtUtc").CurrentValue = now.AddYears(1);
            await db.SaveChangesAsync();

            db.CompanyMemberships.Add(new UserCompanyMembership
            {
                CompanyId = company.Id,
                UserId = admin!.Id,
                Role = "CompanyAdmin",
                IsActive = true
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            logger.LogInformation("Company {CompanyId} created by SuperAdmin with initial CompanyAdmin {AdminUserId}.", company.Id, admin.Id);
            TempData["CompanyAdminNotice"] = $"شرکت «{company.Name}» ایجاد شد؛ مدیر اولیه آن تعیین شد و پشتیبانی رایگان تا {now.AddYears(1):yyyy/MM/dd} فعال است.";
            return RedirectToPage();
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            logger.LogWarning(ex, "Company onboarding failed for code {CompanyCode}.", code);
            ModelState.AddModelError(string.Empty, "ثبت شرکت انجام نشد؛ کد شرکت یا عضویت تکراری است. اطلاعات را بررسی کنید.");
            await LoadAsync();
            return Page();
        }
    }

    public async Task<IActionResult> OnPostToggleAsync(int companyId)
    {
        var company = await db.Companies.IgnoreQueryFilters().SingleOrDefaultAsync(c => c.Id == companyId);
        if (company is null) return NotFound();
        company.IsActive = !company.IsActive;
        await db.SaveChangesAsync();
        logger.LogInformation("Company {CompanyId} active state changed to {IsActive} by SuperAdmin.", company.Id, company.IsActive);
        TempData["CompanyAdminNotice"] = company.IsActive ? "شرکت دوباره فعال شد." : "شرکت غیرفعال شد؛ ورود کاربران آن مسدود می‌شود.";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Companies = await db.Companies.IgnoreQueryFilters().AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CompanyRow(
                c.Id, c.Name, c.Code, c.IsActive,
                EF.Property<DateTime>(c, "SupportStartedAtUtc"),
                EF.Property<DateTime>(c, "SupportEndsAtUtc")))
            .ToListAsync();
    }
}
