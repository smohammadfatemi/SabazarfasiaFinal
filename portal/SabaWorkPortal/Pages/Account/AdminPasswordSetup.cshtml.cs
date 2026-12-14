using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.Account;

[EnableRateLimiting("InitialSetup")]
public sealed class AdminPasswordSetupModel(
    UserManager<PortalUser> users,
    PortalDbContext db,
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

        // Password update, one-time marker and audit event commit as one unit.
        var marker = new Claim(CompletionClaim, "true");
        await using var transaction = await db.Database.BeginTransactionAsync(HttpContext.RequestAborted);
        var resetToken = await users.GeneratePasswordResetTokenAsync(admin);
        var resetResult = await users.ResetPasswordAsync(admin, resetToken, Password);
        if (!resetResult.Succeeded)
        {
            await transaction.RollbackAsync(HttpContext.RequestAborted);
            await LogBootstrapEventAsync(admin, "security.password.bootstrap_reset.failed",
                string.Join(",", resetResult.Errors.Select(x => x.Code)));
            foreach (var error in resetResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        var markerResult = await users.AddClaimAsync(admin, marker);
        if (!markerResult.Succeeded)
        {
            await transaction.RollbackAsync(HttpContext.RequestAborted);
            await LogBootstrapEventAsync(admin, "security.password.bootstrap_reset.failed",
                string.Join(",", markerResult.Errors.Select(x => x.Code)));
            foreach (var error in markerResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        await LogBootstrapEventAsync(admin, "security.password.bootstrap_reset.succeeded", "one_time_key");
        await transaction.CommitAsync(HttpContext.RequestAborted);
        logger.LogWarning("One-time manual password setup completed for the configured superadmin account.");
        return RedirectToPage("/Account/Login", new { passwordUpdated = true });
    }

    private async Task LogBootstrapEventAsync(PortalUser account, string actionKey, string detail)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var description = $"{actionKey}; account={account.UserName}; detail={detail}; ip={ip}";
        await db.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO dbo.ActivityLogs
    (CompanyId, UserId, ActionKey, Description, EntityType, EntityId, OccurredAt)
SELECT m.CompanyId, {account.Id}, {actionKey}, {description}, N'PortalUser', {account.Id}, SYSUTCDATETIME()
FROM dbo.CompanyMemberships AS m
INNER JOIN dbo.Companies AS c ON c.Id = m.CompanyId AND c.IsActive = 1
WHERE m.UserId = {account.Id} AND m.IsActive = 1;");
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