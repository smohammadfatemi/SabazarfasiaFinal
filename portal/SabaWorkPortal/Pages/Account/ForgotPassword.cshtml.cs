using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
namespace SabaWorkPortal.Pages.Account;
public class ForgotPasswordModel(UserManager<PortalUser> users, ISmsSender sms) : PageModel {
 [BindProperty] public string Mobile { get; set; } = "";
 public async Task<IActionResult> OnPostAsync() {
  var normalized=Mobile.Trim();
  var user=await users.Users.FirstOrDefaultAsync(u=>u.PhoneNumber==normalized && u.PhoneNumberConfirmed);
  if(user is not null) { var token=await users.GeneratePasswordResetTokenAsync(user); var encoded=WebEncoders.Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(token)); var link=$"{Request.Scheme}://{Request.Host}/Account/ResetPassword?user={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(encoded)}"; await sms.SendAsync(normalized,$"صبا ظرف آسیا: برای بازیابی گذرواژه از پیوند زیر استفاده کنید. آن را محرمانه نگه دارید: {link}"); }
  return RedirectToPage("/Account/RecoverySent");
 }
}