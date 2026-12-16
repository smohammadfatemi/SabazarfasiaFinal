using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SabaWorkPortal.Pages.Forms;

[Authorize]
public sealed class IndexModel : PageModel
{
    public void OnGet()
    {
        ViewData["Title"] = "فرم‌های سازمانی";
    }
}