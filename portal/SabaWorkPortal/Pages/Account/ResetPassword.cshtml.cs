using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Account;

[EnableRateLimiting("AccountRecovery")]
public class ResetPasswordModel(UserManager<PortalUser> users, ISmsSender sms, ILogger<ResetPasswordModel> logger, IEmailSender? email = null) : PageModel
{
    [BindProperty] public string UserId { get; set; } = "";
    [BindProperty] public string Token { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public string ConfirmPassword { get; set; } = "";

    public IActionResult OnGet(string user, string token)
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        UserId = user;
        try
        {
            Token = System.Text.Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch
        {
            ModelState.AddModelError(string.Empty, "پیوند بازیابی نامعتبر است.");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (string.IsNullOrWhiteSpace(UserId) || string.IsNullOrWhiteSpace(Token))
        {
            ModelState.AddModelError(string.Empty, "پیوند بازیابی معتبر نیست.");
            return Page();
        }

        if (Password != ConfirmPassword)
        {
            ModelState.AddModelError(nameof(ConfirmPassword), "گذرواژه‌ها یکسان نیستند.");
            return Page();
        }

        var user = await users.FindByIdAsync(UserId);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "پیوند بازیابی معتبر نیست.");
            return Page();
        }

        var result = await users.ResetPasswordAsync(user, Token, Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return Page();
        }

        await users.ResetAccessFailedCountAsync(user);
        await users.SetLockoutEndDateAsync(user, null);
        await users.UpdateSecurityStampAsync(user);
        if (!string.IsNullOrWhiteSpace(user.PhoneNumber) && user.PhoneNumberConfirmed)
        {
            try
            {
                await sms.SendAsync(user.PhoneNumber, "صبا ظرف آسیا: گذرواژه حساب پورتال شما با موفقیت تغییر کرد. اگر این کار توسط شما انجام نشده، فوراً با مدیر سامانه تماس بگیرید.");
            }
            catch (Exception ex) { logger.LogError(ex, "Password change SMS notification failed."); }
        }
        if (email is not null && user.EmailConfirmed && !string.IsNullOrWhiteSpace(user.Email))
        {
            try
            {
                await email.SendAsync(user.Email, "تغییر گذرواژه پورتال صبا ظرف آسیا",
                    "<div dir=\"rtl\"><p>گذرواژه حساب پورتال شما با موفقیت تغییر کرد.</p><p>اگر این کار توسط شما انجام نشده، فوراً با مدیر سامانه تماس بگیرید.</p></div>",
                    HttpContext.RequestAborted);
            }
            catch (Exception ex) { logger.LogError(ex, "Password change email notification failed."); }
        }
        return RedirectToPage("/Account/Login", new { passwordUpdated = true });
    }
}