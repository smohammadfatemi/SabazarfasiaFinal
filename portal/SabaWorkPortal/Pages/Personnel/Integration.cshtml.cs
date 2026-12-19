using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class IntegrationModel : PageModel
{
    public IActionResult OnGet() => Redirect("/Admin/Integrations");
}