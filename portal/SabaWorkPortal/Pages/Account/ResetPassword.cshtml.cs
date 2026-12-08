using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using SabaWorkPortal.Services;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Account;

[EnableRateLimiting("AccountRecovery")]
public class ResetPasswordModel(UserManager<PortalUser> users, ISmsSender sms, ILogger<ResetPasswordModel> logger) : PageModel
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
            ModelState.AddModelError(string.Empty, "گذرواژه‌ها یکسان نیستند.");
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

        if (!string.IsNullOrWhiteSpace(user.PhoneNumber) && user.PhoneNumberConfirmed)
        {
            try
            {
                await sms.SendAsync(user.PhoneNumber, "صبا ظرف آسیا: گذرواژه حساب پورتال شما با موفقیت تغییر کرد. اگر این کار توسط شما انجام نشده، فوراً با مدیر سامانه تماس بگیرید.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Password change notification SMS delivery failed.");
            }
        }

        return RedirectToPage("/Account/Login");
    }
}
