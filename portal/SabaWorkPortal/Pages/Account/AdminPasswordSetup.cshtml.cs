using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Account;

[EnableRateLimiting("InitialSetup")]
public sealed class AdminPasswordSetupModel(
    UserManager<PortalUser> users,
    IConfiguration configuration,
    ILogger<AdminPasswordSetupModel> logger) : PageModel
{
    private const string CompletionClaim = "ManualAdminPasswordSetupCompleted";

    [BindProperty] public string SetupKey { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public string ConfirmPassword { get; set; } = "";

    public bool IsConfigured => GetConfiguredKey() is not null;

    public void OnGet()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";

        var configuredKey = GetConfiguredKey();
        if (configuredKey is null || !FixedTimeKeyMatch(configuredKey, SetupKey))
        {
            ModelState.AddModelError(string.Empty, "کلید راه‌اندازی معتبر نیست یا قابلیت تنظیم دستی فعال نشده است.");
            return Page();
        }

        if (Password != ConfirmPassword)
        {
            ModelState.AddModelError(nameof(ConfirmPassword), "تکرار گذرواژه با گذرواژه جدید یکسان نیست.");
            return Page();
        }

        var admin = await users.FindByNameAsync("superadmin");
        if (admin is null)
        {
            ModelState.AddModelError(string.Empty, "حساب مدیر اصلی پیدا نشد.");
            return Page();
        }

        var claims = await users.GetClaimsAsync(admin);
        if (claims.Any(c => c.Type == CompletionClaim && c.Value == "true"))
        {
            ModelState.AddModelError(string.Empty, "تنظیم دستی گذرواژه قبلاً انجام شده است. این صفحه دیگر قابل استفاده نیست.");
            return Page();
        }

        // Claim is persisted before password reset to make the one-time operation replay-safe.
        var marker = new Claim(CompletionClaim, "true");
        var markerResult = await users.AddClaimAsync(admin, marker);
        if (!markerResult.Succeeded)
        {
            logger.LogError("Could not reserve the one-time admin password setup operation.");
            ModelState.AddModelError(string.Empty, "ثبت امن عملیات ممکن نشد. با مدیر فنی تماس بگیرید.");
            return Page();
        }

        var resetToken = await users.GeneratePasswordResetTokenAsync(admin);
        var resetResult = await users.ResetPasswordAsync(admin, resetToken, Password);
        if (!resetResult.Succeeded)
        {
            await users.RemoveClaimAsync(admin, marker);
            foreach (var error in resetResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        logger.LogWarning("One-time manual password setup completed for the configured superadmin account.");
        return RedirectToPage("/Account/Login", new { passwordUpdated = true });
    }

    private string? GetConfiguredKey()
    {
        var key = configuration["Bootstrap:PasswordResetKey"];
        return !string.IsNullOrWhiteSpace(key) && Encoding.UTF8.GetByteCount(key) >= 40
            ? key
            : null;
    }

    private static bool FixedTimeKeyMatch(string expected, string supplied)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied ?? "");
        return expectedBytes.Length == suppliedBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
    }
}
