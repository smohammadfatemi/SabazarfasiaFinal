using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SabaWorkPortal.Pages.Sales;

[Authorize]
public sealed class SyncMasterDataModel : PageModel
{
    public IActionResult OnGet() => StatusCode(StatusCodes.Status410Gone);
    public IActionResult OnPostSync() => StatusCode(StatusCodes.Status410Gone);
}
