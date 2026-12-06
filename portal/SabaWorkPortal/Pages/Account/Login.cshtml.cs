using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Account;

[EnableRateLimiting("AccountLogin")]
public class LoginModel(SignInManager<PortalUser> signIn, UserManager<PortalUser> users, IActiveDirectoryAuthenticator ad) : PageModel
{
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public bool RememberMe { get; set; }
    public bool ActiveDirectoryEnabled => ad.Enabled;

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        Username = (Username ?? "").Trim();
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
        {
            ModelState.AddModelError(string.Empty, "نام کاربری و گذرواژه را وارد کنید.");
            return Page();
        }

        var result = await signIn.PasswordSignInAsync(Username, Password, RememberMe, lockoutOnFailure: true);
        if (result.Succeeded) return RedirectToPage("/Index");

        // Never let the AD fallback bypass local account lockout, a required second
        // factor, or an Identity "not allowed" decision for an existing local account.
        if (result.IsLockedOut || result.RequiresTwoFactor || result.IsNotAllowed)
        {
            ModelState.AddModelError(string.Empty, "ورود مجاز نیست؛ وضعیت امنیتی حساب را بررسی کنید یا با مدیر سامانه تماس بگیرید.");
            return Page();
        }

        if (ad.Enabled)
        {
            var profile = await ad.AuthenticateAsync(Username, Password, HttpContext.RequestAborted);
            if (profile is not null)
            {
                var local = await users.FindByNameAsync(profile.Username);
                if (local is null)
                {
                    var email = profile.Email;
                    local = new PortalUser { UserName = profile.Username, Email = email, DisplayName = profile.DisplayName, Department = profile.Department ?? "" };
                    var created = await users.CreateAsync(local);
                    if (!created.Succeeded)
                    {
                        ModelState.AddModelError(string.Empty, "ورود سازمانی تأیید شد اما ایجاد حساب داخلی ممکن نشد؛ با مدیر سامانه تماس بگیرید.");
                        return Page();
                    }
                }
                else
                {
                    // AD authentication must not become an alternate route around the
                    // canonical local account's lockout, sign-in eligibility, or MFA policy.
                    if (await users.IsLockedOutAsync(local)
                        || !await signIn.CanSignInAsync(local)
                        || local.TwoFactorEnabled)
                    {
                        ModelState.AddModelError(string.Empty,
                            "ورود سازمانی برای این حساب به دلیل محدودیت امنیتی یا نیاز به تأیید دومرحله‌ای مجاز نیست؛ با مدیر سامانه تماس بگیرید.");
                        return Page();
                    }

                    local.DisplayName = profile.DisplayName;
                    local.Department = profile.Department ?? local.Department;
                    if (!string.IsNullOrWhiteSpace(profile.Email) && local.Email != profile.Email) local.Email = profile.Email;
                    await users.UpdateAsync(local);
                }
                await signIn.SignInAsync(local, RememberMe);
                return RedirectToPage("/Index");
            }
        }

        ModelState.AddModelError(string.Empty, "نام کاربری یا گذرواژه نادرست است، یا حساب موقتاً قفل شده.");
        return Page();
    }
}
