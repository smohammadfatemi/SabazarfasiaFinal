using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Setup;

[EnableRateLimiting("InitialSetup")]
public sealed class InitialModel(
    PortalDbContext db,
    UserManager<PortalUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IConfiguration configuration) : PageModel
{
    [BindProperty] public string SetupToken { get; set; } = "";
    [BindProperty] public string CompanyName { get; set; } = "";
    [BindProperty] public string CompanyCode { get; set; } = "";
    [BindProperty] public string AdminDisplayName { get; set; } = "";
    [BindProperty] public string AdminEmail { get; set; } = "";
    [BindProperty] public string AdminPassword { get; set; } = "";
    [BindProperty] public string ConfirmPassword { get; set; } = "";

    public async Task<IActionResult> OnGetAsync()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        return await IsSetupAvailableAsync() ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        if (!await IsSetupAvailableAsync()) return NotFound();

        if (!TokenMatches())
            ModelState.AddModelError(string.Empty, "کلید راه‌اندازی معتبر نیست.");

        CompanyName = (CompanyName ?? "").Trim();
        CompanyCode = (CompanyCode ?? "").Trim().ToUpperInvariant();
        AdminDisplayName = (AdminDisplayName ?? "").Trim();
        AdminEmail = (AdminEmail ?? "").Trim();
        AdminPassword = AdminPassword ?? "";
        ConfirmPassword = ConfirmPassword ?? "";

        if (CompanyName.Length is < 2 or > 120)
            ModelState.AddModelError(nameof(CompanyName), "نام شرکت باید بین ۲ تا ۱۲۰ نویسه باشد.");
        if (!Regex.IsMatch(CompanyCode, "^[A-Z0-9-]{3,20}$", RegexOptions.CultureInvariant))
            ModelState.AddModelError(nameof(CompanyCode), "کد شرکت باید ۳ تا ۲۰ نویسه و فقط شامل حروف انگلیسی، عدد یا خط تیره باشد.");
        if (AdminDisplayName.Length is < 2 or > 80)
            ModelState.AddModelError(nameof(AdminDisplayName), "نام مدیر باید بین ۲ تا ۸۰ نویسه باشد.");
        if (AdminEmail.Length is < 5 or > 254 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(AdminEmail))
            ModelState.AddModelError(nameof(AdminEmail), "نشانی ایمیل مدیر معتبر نیست.");
        if (AdminPassword.Length is < 10 or > 128 || AdminPassword != ConfirmPassword)
            ModelState.AddModelError(nameof(AdminPassword), "گذرواژه باید حداقل ۱۰ نویسه باشد و با تکرار آن یکسان باشد.");

        if (!ModelState.IsValid) return Page();

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        // Re-check inside the transaction so the one-time setup cannot provision two first companies.
        if (await db.Companies.AnyAsync(cancellationToken) || await db.Users.AnyAsync(cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return NotFound();
        }

        foreach (var roleName in new[] { "CompanyAdmin", "Employee", "Technician", "SuperAdmin" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!roleResult.Succeeded)
                {
                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError(string.Empty, "ایجاد نقش اولیه ناموفق بود: " + error.Code);
                    await transaction.RollbackAsync(cancellationToken);
                    return Page();
                }
            }
        }

        var admin = new PortalUser
        {
            UserName = AdminEmail,
            Email = AdminEmail,
            DisplayName = AdminDisplayName,
            EmailConfirmed = false
        };

        var createUser = await userManager.CreateAsync(admin, AdminPassword);
        if (!createUser.Succeeded)
        {
            foreach (var error in createUser.Errors)
                ModelState.AddModelError(string.Empty, "ایجاد حساب مدیر ناموفق بود: " + error.Description);
            await transaction.RollbackAsync(cancellationToken);
            return Page();
        }

        // The one-time first-install owner receives global SuperAdmin plus company-scoped CompanyAdmin.
        // No later user-registration path can grant this global role.
        var grantSuperAdmin = await userManager.AddToRoleAsync(admin, "SuperAdmin");
        if (!grantSuperAdmin.Succeeded)
        {
            foreach (var error in grantSuperAdmin.Errors)
                ModelState.AddModelError(string.Empty, "اعطای دسترسی مدیر کل ناموفق بود: " + error.Code);
            await transaction.RollbackAsync(cancellationToken);
            return Page();
        }

        var company = new Company
        {
            Name = CompanyName,
            Code = CompanyCode,
            IsActive = true
        };
        db.Companies.Add(company);
        await db.SaveChangesAsync(cancellationToken);

        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = admin.Id,
            CompanyId = company.Id,
            Role = "CompanyAdmin",
            IsActive = true
        });
        await db.SaveInitialSetupMembershipAsync(company.Id, admin.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        Response.Cookies.Append("ActiveCompany", company.Id.ToString(), new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            IsEssential = true,
            MaxAge = TimeSpan.FromHours(8),
            Path = "/"
        });

        TempData["InitialSetupCompleted"] = true;
        return RedirectToPage("/Account/Login");
    }

    private async Task<bool> IsSetupAvailableAsync()
    {
        var enabled = configuration.GetValue<bool>("Bootstrap:EnableInitialSetup");
        var token = configuration["Bootstrap:SetupToken"];
        if (!enabled || string.IsNullOrWhiteSpace(token) || Encoding.UTF8.GetByteCount(token) < 32)
            return false;

        return !await db.Companies.AnyAsync() && !await db.Users.AnyAsync();
    }

    private bool TokenMatches()
    {
        var expected = configuration["Bootstrap:SetupToken"] ?? "";
        var suppliedBytes = Encoding.UTF8.GetBytes(SetupToken ?? "");
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        return suppliedBytes.Length == expectedBytes.Length
            && CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes);
    }
}
