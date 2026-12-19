using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class PayrollModel : PageModel
{
    // Payroll is managed from the portal's own database. Tadbir is not queried at runtime.
    public IActionResult OnGet() => RedirectToPage("/Personnel/PayrollManage");
}
