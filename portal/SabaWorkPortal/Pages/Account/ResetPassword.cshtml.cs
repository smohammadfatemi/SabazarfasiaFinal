using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Models;
namespace SabaWorkPortal.Pages.Account;
public class ResetPasswordModel(UserManager<PortalUser> users) : PageModel {
 [BindProperty] public string UserId {get;set;}=""; [BindProperty] public string Token {get;set;}=""; [BindProperty] public string Password {get;set;}=""; [BindProperty] public string ConfirmPassword {get;set;}="";
 public IActionResult OnGet(string user,string token) { UserId=user; try{Token=System.Text.Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));}catch{ModelState.AddModelError("","پیوند بازیابی نامعتبر است.");} return Page(); }
 public async Task<IActionResult> OnPostAsync() { if(Password!=ConfirmPassword){ModelState.AddModelError("","گذرواژه‌ها یکسان نیستند.");return Page();} var user=await users.FindByIdAsync(UserId); if(user is null){ModelState.AddModelError("","پیوند بازیابی معتبر نیست.");return Page();} var result=await users.ResetPasswordAsync(user,Token,Password); if(!result.Succeeded){foreach(var e in result.Errors)ModelState.AddModelError("",e.Description);return Page();} return RedirectToPage("/Account/Login"); }
}