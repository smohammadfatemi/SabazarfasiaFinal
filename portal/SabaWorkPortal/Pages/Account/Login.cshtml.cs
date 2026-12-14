using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Account;

[EnableRateLimiting("AccountLogin")]
public class LoginModel(
    SignInManager<PortalUser> signIn,
    UserManager<PortalUser> users,
    IActiveDirectoryAuthenticator ad,
    PortalDbContext db) : PageModel
{
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public bool RememberMe { get; set; }
    public bool ActiveDirectoryEnabled => ad.Enabled;

    public bool PasswordUpdated { get; private set; }
    public void OnGet(bool passwordUpdated = false) => PasswordUpdated = passwordUpdated;

    public async Task<IActionResult> OnPostAsync()
    {
        Username = (Username ?? "").Trim();
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
        {
            ModelState.AddModelError(string.Empty, "نام کاربری و گذرواژه را وارد کنید.");
            return Page();
        }

        var result = await signIn.PasswordSignInAsync(Username, Password, RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var signedInUser = await users.FindByNameAsync(Username);
            if (signedInUser is not null)
                await LogAuthenticationEventAsync(signedInUser, "security.authentication.local_login.succeeded");
            return RedirectToPage("/Index");
        }

        // Never let the AD fallback bypass local account lockout, a required second
        // factor, or an Identity "not allowed" decision for an existing local account.
        if (result.IsLockedOut || result.RequiresTwoFactor || result.IsNotAllowed)
        {
            var blockedUser = await users.FindByNameAsync(Username);
            if (blockedUser is not null)
                await LogAuthenticationEventAsync(blockedUser, "security.authentication.login.blocked");
            ModelState.AddModelError(string.Empty, "ورود مجاز نیست؛ وضعیت امنیتی حساب را بررسی کنید یا با مدیر سامانه تماس بگیرید.");
            return Page();
        }

        var localAccount = await users.FindByNameAsync(Username);
        if (localAccount is null && Username.Contains('@'))
            localAccount = await users.FindByNameAsync(Username[..Username.IndexOf('@')]);

        var companyIds = localAccount is null
            ? new List<int>()
            : await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                .Where(m => m.UserId == localAccount.Id && m.IsActive && m.Company != null && m.Company.IsActive)
                .Select(m => m.CompanyId).Distinct().ToListAsync(HttpContext.RequestAborted);

        var companyDirectories = companyIds.Count == 0
            ? new List<CompanyIntegrationConnection>()
            : await db.CompanyIntegrationConnections.IgnoreQueryFilters().AsNoTracking()
                .Where(c => companyIds.Contains(c.CompanyId)
                    && c.Kind == CompanyIntegrationKind.ActiveDirectory
                    && c.IsEnabled && c.UseTls)
                .ToListAsync(HttpContext.RequestAborted);

        var selectedDirectory = CompanyDirectorySelector.SelectForUser(companyDirectories, Username);

        if (ad.Enabled || companyDirectories.Count > 0)
        {
            var profile = selectedDirectory is not null
                ? await ad.AuthenticateAsync(selectedDirectory, Username, Password, HttpContext.RequestAborted)
                : companyDirectories.Count == 0
                    ? await ad.AuthenticateAsync(Username, Password, HttpContext.RequestAborted)
                    : null;
            if (profile is not null)
            {
                // AD authentication proves the network identity, not portal authorization.
                // Accounts and company memberships must be provisioned by a portal administrator.
                var local = localAccount ?? await users.FindByNameAsync(profile.Username);
                if (local is null)
                {
                    ModelState.AddModelError(string.Empty,
                        "ورود شبکه تأیید شد، اما حساب پورتال برای شما از قبل ایجاد نشده است. با مدیر سامانه تماس بگیرید.");
                    return Page();
                }

                // Keep the canonical local Identity account's security policy in force.
                if (await users.IsLockedOutAsync(local)
                    || !await signIn.CanSignInAsync(local)
                    || local.TwoFactorEnabled)
                {
                    ModelState.AddModelError(string.Empty,
                        "ورود سازمانی برای این حساب به دلیل محدودیت امنیتی یا نیاز به تأیید دومرحله‌ای مجاز نیست؛ با مدیر سامانه تماس بگیرید.");
                    return Page();
                }

                var hasActiveMembership = await db.CompanyMemberships.IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(m => m.UserId == local.Id
                        && m.IsActive
                        && m.Company != null
                        && m.Company.IsActive,
                        HttpContext.RequestAborted);

                if (!hasActiveMembership)
                {
                    ModelState.AddModelError(string.Empty,
                        "حساب پورتال شما عضویت فعال در هیچ شرکتی ندارد. مدیر سامانه باید دسترسی شما را بررسی کند.");
                    return Page();
                }

                if (!string.IsNullOrWhiteSpace(profile.Email)
                    && !string.Equals(local.Email, profile.Email, StringComparison.OrdinalIgnoreCase))
                {
                    var emailOwner = await users.FindByEmailAsync(profile.Email);
                    if (emailOwner is not null && emailOwner.Id != local.Id)
                    {
                        ModelState.AddModelError(string.Empty,
                            "اطلاعات ایمیل حساب سازمانی با حساب پورتال دیگری تداخل دارد. با مدیر سامانه تماس بگیرید.");
                        return Page();
                    }

                    local.Email = profile.Email.Trim();
                }

                local.DisplayName = profile.DisplayName;
                local.Department = profile.Department ?? local.Department;

                var update = await users.UpdateAsync(local);
                if (!update.Succeeded)
                {
                    ModelState.AddModelError(string.Empty,
                        "ورود سازمانی تأیید شد، اما به‌روزرسانی امن حساب پورتال ممکن نشد. با مدیر سامانه تماس بگیرید.");
                    return Page();
                }

                await signIn.SignInAsync(local, RememberMe);
                await LogAuthenticationEventAsync(local, "security.authentication.ad_login.succeeded");
                return RedirectToPage("/Index");
            }
        }

        if (localAccount is not null)
            await LogAuthenticationEventAsync(localAccount, "security.authentication.login.failed");
        ModelState.AddModelError(string.Empty, "نام کاربری یا گذرواژه نادرست است، یا حساب موقتاً قفل شده.");
        return Page();
    }

    private async Task LogAuthenticationEventAsync(PortalUser account, string actionKey)
    {
        var companyIds = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.UserId == account.Id && m.IsActive && m.Company != null && m.Company.IsActive)
            .Select(m => m.CompanyId).Distinct().ToListAsync(HttpContext.RequestAborted);
        if (companyIds.Count == 0) return;

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        foreach (var companyId in companyIds)
        {
            db.ActivityLogs.Add(new PortalActivityLog
            {
                CompanyId = companyId,
                UserId = account.Id,
                ActionKey = actionKey,
                Description = $"{actionKey}; account={account.UserName}; ip={ip}",
                EntityType = "PortalUser",
                EntityId = account.Id,
                OccurredAt = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync(HttpContext.RequestAborted);
    }
}