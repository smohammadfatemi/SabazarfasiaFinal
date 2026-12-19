using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SabaWorkPortal.Pages.Manufacturing;

public sealed class CostingRedirectModel : PageModel
{
    public IActionResult OnGet() => Redirect("/Finance/Costing");
}