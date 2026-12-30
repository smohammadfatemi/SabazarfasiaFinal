using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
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
    PortalDbContext db,
    IDataProtectionProvider dataProtectionProvider) : PageModel
{
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public bool RememberMe { get; set; }
    [BindProperty] public string CaptchaAnswer { get; set; } = "";
    [BindProperty] public string CaptchaToken { get; set; } = "";
    public string CaptchaQuestion { get; private set; } = "";
    private readonly IDataProtector captchaProtector = dataProtectionProvider.CreateProtector("SabaWorkPortal.LoginCaptcha.v1");
    public bool ActiveDirectoryEnabled => ad.Enabled;

    public bool PasswordUpdated { get; private set; }
    public void OnGet(bool passwordUpdated = false)
    {
        PasswordUpdated = passwordUpdated;
        CreateCaptcha();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ValidateCaptcha())
        {
            CreateCaptcha();
            CaptchaAnswer = string.Empty;
            ModelState.Remove(nameof(CaptchaToken));
            ModelState.Remove(nameof(CaptchaAnswer));
            ModelState.AddModelError(nameof(CaptchaAnswer), "پاسخ پرسش امنیتی صحیح نیست یا زمان آن گذشته است.");
            return Page();
        }

        // Rotate the challenge before any later validation or authentication failure is rendered.
        CreateCaptcha();
        CaptchaAnswer = string.Empty;
        ModelState.Remove(nameof(CaptchaToken));
        ModelState.Remove(nameof(CaptchaAnswer));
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
            return LocalRedirect(GetSafeReturnUrl());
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
                return LocalRedirect(GetSafeReturnUrl());
            }
        }

        if (localAccount is not null)
            await LogAuthenticationEventAsync(localAccount, "security.authentication.login.failed");
        ModelState.AddModelError(string.Empty, localAccount is null
            ? "برای این نام کاربری هنوز حساب و عضویت فعال پورتال ایجاد نشده است؛ با مدیر سامانه تماس بگیرید."
            : "نام کاربری یا گذرواژه نادرست است، یا حساب موقتاً قفل شده.");
        return Page();
    }


    private string GetSafeReturnUrl() => !string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl)
        ? ReturnUrl
        : "/Index";

    private void CreateCaptcha()
    {
        var first = RandomNumberGenerator.GetInt32(2, 10);
        var second = RandomNumberGenerator.GetInt32(2, 10);
        CaptchaQuestion = $"{first} + {second} = ؟";
        CaptchaToken = captchaProtector.Protect($"{first}:{second}:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}");
    }

    private bool ValidateCaptcha()
    {
        try
        {
            var values = captchaProtector.Unprotect(CaptchaToken).Split(':');
            if (values.Length != 3
                || !int.TryParse(values[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
                || !int.TryParse(values[1], NumberStyles.None, CultureInfo.InvariantCulture, out var second)
                || !long.TryParse(values[2], NumberStyles.None, CultureInfo.InvariantCulture, out var issuedAt))
                return false;

            var age = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - issuedAt;
            if (age < 0 || age > 300) return false;

            var normalized = NormalizeCaptchaDigits(CaptchaAnswer);
            return int.TryParse(normalized, NumberStyles.None, CultureInfo.InvariantCulture, out var answer)
                && answer == first + second;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static string NormalizeCaptchaDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var chars = value.Trim().ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '۰' and <= '۹') chars[i] = (char)('0' + chars[i] - '۰');
            else if (chars[i] is >= '٠' and <= '٩') chars[i] = (char)('0' + chars[i] - '٠');
        }
        return new string(chars);
    }

    private async Task LogAuthenticationEventAsync(PortalUser account, string actionKey)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var description = $"{actionKey}; account={account.UserName}; ip={ip}";
        await db.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO dbo.ActivityLogs
    (CompanyId, UserId, ActionKey, Description, EntityType, EntityId, OccurredAt)
SELECT m.CompanyId, {account.Id}, {actionKey}, {description}, N'PortalUser', {account.Id}, SYSUTCDATETIME()
FROM dbo.CompanyMemberships AS m
INNER JOIN dbo.Companies AS c ON c.Id = m.CompanyId AND c.IsActive = 1
WHERE m.UserId = {account.Id} AND m.IsActive = 1;");
    }
}