using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SabaWorkPortal.Pages.UMIMOM;

[Authorize]
public sealed class IndexModel : PageModel
{
    public IActionResult OnGet() => Redirect("/UMIMOM/app/index.html?mode=connected");
}
