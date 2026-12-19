using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Account;

[Authorize]
[EnableRateLimiting("AccountRecovery")]
public sealed class ChangePasswordModel(
    UserManager<PortalUser> users,
    SignInManager<PortalUser> signIn,
    PortalDbContext db,
    ILogger<ChangePasswordModel> logger,
    ISmsSender? sms = null,
    IEmailSender? email = null) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool HasLocalPassword { get; private set; }
    public string? SuccessMessage { get; private set; }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "گذرواژه فعلی را وارد کنید.")]
        [DataType(DataType.Password)]
        [StringLength(256)]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "گذرواژه جدید را وارد کنید.")]
        [DataType(DataType.Password)]
        [StringLength(256, MinimumLength = 10, ErrorMessage = "گذرواژه جدید باید حداقل ۱۰ نویسه داشته باشد.")]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "تکرار گذرواژه جدید را وارد کنید.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "گذرواژه جدید و تکرار آن یکسان نیستند.")]
        public string ConfirmPassword { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync(bool changed = false)
    {
        SetNoStoreHeaders();
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        HasLocalPassword = await users.HasPasswordAsync(user);
        if (changed)
            SuccessMessage = "گذرواژه حساب پورتال با موفقیت تغییر کرد.";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        SetNoStoreHeaders();
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        HasLocalPassword = await users.HasPasswordAsync(user);
        if (!HasLocalPassword)
        {
            ModelState.AddModelError(string.Empty,
                "برای این حساب گذرواژه محلی پورتال تعریف نشده است. اگر از حساب سازمانی استفاده می‌کنید، تغییر گذرواژه باید از مسیر مدیریت هویت سازمان انجام شود.");
            return Page();
        }

        if (!ModelState.IsValid) return Page();

        var result = await users.ChangePasswordAsync(user, Input.CurrentPassword, Input.NewPassword);
        if (!result.Succeeded)
        {
            await WriteAuditAsync(user, "security.password.self_change.failed", cancellationToken);
            if (result.Errors.Any(error => error.Code == "PasswordMismatch"))
            {
                ModelState.AddModelError("Input.CurrentPassword", "گذرواژه فعلی نادرست است.");
            }
            else
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        await signIn.RefreshSignInAsync(user);
        await WriteAuditAsync(user, "security.password.self_change.succeeded", cancellationToken);
        await NotifyPasswordChangedAsync(user, cancellationToken);
        return RedirectToPage("/Account/ChangePassword", new { changed = true });
    }

    private void SetNoStoreHeaders()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
    }

    private async Task WriteAuditAsync(PortalUser user, string actionKey, CancellationToken cancellationToken)
    {
        var companyIds = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.UserId == user.Id && m.IsActive)
            .Select(m => m.CompanyId)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (companyIds.Count == 0) return;

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var description = $"{actionKey}; ip={ip}";
        var occurredAt = DateTime.UtcNow;
        foreach (var companyId in companyIds)
        {
            db.ActivityLogs.Add(new PortalActivityLog
            {
                CompanyId = companyId,
                UserId = user.Id,
                ActionKey = actionKey,
                Description = description,
                EntityType = "PortalUser",
                EntityId = user.Id,
                OccurredAt = occurredAt
            });
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task NotifyPasswordChangedAsync(PortalUser user, CancellationToken cancellationToken)
    {
        const string smsMessage = "صبا ظرف آسیا: گذرواژه حساب پورتال شما تغییر کرد. اگر این کار توسط شما انجام نشده است، فوراً با مدیر سامانه تماس بگیرید.";
        const string emailSubject = "تغییر گذرواژه پورتال صبا ظرف آسیا";
        const string emailBody = "<div dir=\"rtl\"><p>گذرواژه حساب پورتال شما با موفقیت تغییر کرد.</p><p>اگر این کار توسط شما انجام نشده است، فوراً با مدیر سامانه تماس بگیرید.</p></div>";

        if (sms is not null && user.PhoneNumberConfirmed && !string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            try
            {
                await sms.SendAsync(user.PhoneNumber, smsMessage, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Password-change SMS notification could not be delivered.");
            }
        }

        if (email is not null && user.EmailConfirmed && !string.IsNullOrWhiteSpace(user.Email))
        {
            try
            {
                await email.SendAsync(user.Email, emailSubject, emailBody, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Password-change email notification could not be delivered.");
            }
        }
    }
}
