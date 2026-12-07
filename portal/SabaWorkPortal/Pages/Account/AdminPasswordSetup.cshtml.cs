using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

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

    public IActionResult OnGet()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return Request.IsHttps ? Page() : StatusCode(StatusCodes.Status400BadRequest);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";

        if (!Request.IsHttps)
            return StatusCode(StatusCodes.Status400BadRequest);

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

        // The Identity EF store and this DbContext share the request-scoped context.
        // Serializable isolation protects the one-time claim check against concurrent submissions.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var admin = await users.FindByNameAsync("superadmin");
            if (admin is null)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(string.Empty, "حساب مدیر اصلی پیدا نشد.");
                return Page();
            }

            var claims = await users.GetClaimsAsync(admin);
            if (claims.Any(c => c.Type == CompletionClaim && c.Value == "true"))
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(string.Empty, "تنظیم دستی گذرواژه قبلاً انجام شده است. این صفحه دیگر قابل استفاده نیست.");
                return Page();
            }

            var resetToken = await users.GeneratePasswordResetTokenAsync(admin);
            var resetResult = await users.ResetPasswordAsync(admin, resetToken, Password);
            if (!resetResult.Succeeded)
            {
                await transaction.RollbackAsync();
                foreach (var error in resetResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }

            // Persist the completion marker in the same database transaction as the password update.
            var markerResult = await users.AddClaimAsync(admin, new Claim(CompletionClaim, "true"));
            if (!markerResult.Succeeded)
            {
                await transaction.RollbackAsync();
                logger.LogError("Could not persist the one-time admin password setup completion marker.");
                ModelState.AddModelError(string.Empty, "ثبت امن پایان عملیات ممکن نشد؛ هیچ تغییری ذخیره نشد. دوباره تلاش کنید.");
                return Page();
            }

            await transaction.CommitAsync();
            logger.LogWarning("One-time manual password setup completed for the configured superadmin account.");
            return RedirectToPage("/Account/Login", new { passwordUpdated = true });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            logger.LogError(ex, "One-time manual superadmin password setup failed and was rolled back.");
            ModelState.AddModelError(string.Empty, "عملیات به‌صورت امن لغو شد و تغییری ذخیره نشد. دوباره تلاش کنید.");
            return Page();
        }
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
