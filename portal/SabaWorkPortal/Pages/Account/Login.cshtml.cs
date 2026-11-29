using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Models;
namespace SabaWorkPortal.Pages.Account;
public class LoginModel(SignInManager<PortalUser> signIn) : PageModel
{
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public bool RememberMe { get; set; }
    public void OnGet() {}
    public async Task<IActionResult> OnPostAsync()
    {
        var result = await signIn.PasswordSignInAsync(Username, Password, RememberMe, lockoutOnFailure:true);
        if (result.Succeeded) return RedirectToPage("/");
        ModelState.AddModelError(string.Empty, "نام کاربری یا گذرواژه نادرست است، یا حساب موقتاً قفل شده.");
        return Page();
    }
}