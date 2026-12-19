using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using System.Text;
namespace SabaWorkPortal.Pages.Account;
[EnableRateLimiting("AccountRecovery")]
public class ForgotPasswordModel(
    UserManager<PortalUser> users, IEmailSender email,
    IConfiguration configuration, ILogger<ForgotPasswordModel> logger) : PageModel
{
    [BindProperty] public string Email { get; set; } = "";
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var address = (Email ?? "").Trim();
        if (address.Length is < 5 or > 254 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(address))
            return RedirectToPage("/Account/RecoverySent");
        var user = await users.Users.SingleOrDefaultAsync(
            u => u.Email == address && u.EmailConfirmed, cancellationToken);
        var baseUrl = configuration["PublicBaseUrl"];
        if (user is not null && Uri.TryCreate(baseUrl, UriKind.Absolute, out var publicUri)
            && publicUri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(publicUri.UserInfo)
            && string.IsNullOrEmpty(publicUri.Query) && string.IsNullOrEmpty(publicUri.Fragment))
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var path = $"/Account/ResetPassword?user={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(encoded)}";
            var link = new Uri(publicUri, path).AbsoluteUri;
            try
            {
                await email.SendAsync(address, "بازیابی گذرواژه پورتال صبا ظرف آسیا",
                    $"<div dir=\"rtl\"><p>درخواست بازیابی گذرواژه حساب شما ثبت شده است.</p><p><a href=\"{System.Net.WebUtility.HtmlEncode(link)}\">تغییر گذرواژه</a></p><p>اگر این درخواست از طرف شما نبوده، پیام را نادیده بگیرید. این پیوند یک‌بارمصرف و زمان‌دار است.</p></div>",
                    cancellationToken);
            }
            catch (Exception ex) { logger.LogError(ex, "Password recovery email delivery failed for a verified account."); }
        }
        else if (user is not null)
            logger.LogError("Password recovery is unavailable: PublicBaseUrl is missing or not a valid HTTPS origin.");
        return RedirectToPage("/Account/RecoverySent");
    }
}