using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using System.Text;
using System.Text.RegularExpressions;

namespace SabaWorkPortal.Pages.Account;

[EnableRateLimiting("AccountRecovery")]
public class ForgotPasswordModel(
    UserManager<PortalUser> users,
    ISmsSender sms,
    IConfiguration configuration,
    ILogger<ForgotPasswordModel> logger) : PageModel
{
    [BindProperty] public string Mobile { get; set; } = "";

    public async Task<IActionResult> OnPostAsync()
    {
        // Normalize Persian/Arabic numerals and common separators before lookup.
        var normalized = (Mobile ?? "").Trim()
            .Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3').Replace('۴','4')
            .Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9')
            .Replace('٠','0').Replace('١','1').Replace('٢','2').Replace('٣','3').Replace('٤','4')
            .Replace('٥','5').Replace('٦','6').Replace('٧','7').Replace('٨','8').Replace('٩','9');
        normalized = Regex.Replace(normalized, "[\\s\\-()]", "");
        if (normalized.StartsWith("+98") && normalized.Length == 13)
            normalized = "0" + normalized[3..];
        if (!Regex.IsMatch(normalized, @"^09[0-9]{9}$"))
            return RedirectToPage("/Account/RecoverySent");

        // Always return the same response to prevent account/phone enumeration.
        var user = await users.Users.FirstOrDefaultAsync(u => u.PhoneNumber == normalized && u.PhoneNumberConfirmed);
        if (user is not null)
        {
            // Never build security links from Request.Host: it is supplied by the incoming request
            // and can be attacker-controlled. Use an explicitly configured HTTPS origin instead.
            var configuredBaseUrl = configuration["PublicBaseUrl"];
            if (Uri.TryCreate(configuredBaseUrl, UriKind.Absolute, out var publicBaseUri)
                && publicBaseUri.Scheme == Uri.UriSchemeHttps
                && string.IsNullOrEmpty(publicBaseUri.UserInfo)
                && string.IsNullOrEmpty(publicBaseUri.Query)
                && string.IsNullOrEmpty(publicBaseUri.Fragment))
            {
                var token = await users.GeneratePasswordResetTokenAsync(user);
                var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var resetPath = $"/Account/ResetPassword?user={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(encoded)}";
                var link = new Uri(publicBaseUri, resetPath).AbsoluteUri;
                try
                {
                    await sms.SendAsync(normalized, $"صبا ظرف آسیا: برای بازیابی گذرواژه از پیوند زیر استفاده کنید. آن را محرمانه نگه دارید: {link}");
                }
                catch (Exception ex)
                {
                    // Preserve the generic response and never expose account existence or gateway details.
                    logger.LogError(ex, "Password recovery SMS delivery failed.");
                }
            }
            else
            {
                logger.LogWarning("Password recovery link was not sent because PublicBaseUrl is missing or is not a valid HTTPS origin.");
            }
        }

        return RedirectToPage("/Account/RecoverySent");
    }
}
