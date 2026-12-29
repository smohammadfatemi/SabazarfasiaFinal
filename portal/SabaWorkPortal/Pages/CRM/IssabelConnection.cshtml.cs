using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.CRM;

[Authorize(Roles = "SuperAdmin,CompanyAdmin")]
public sealed class IssabelConnectionModel(IssabelAmiConnectionService connectionService) : PageModel
{
    public IssabelAmiConnectionResult? Result { get; private set; }

    public IActionResult OnGet() => Page();

    public async Task<IActionResult> OnPostTestAsync(CancellationToken cancellationToken)
    {
        Result = await connectionService.TestConnectionAsync(cancellationToken);
        return Page();
    }
}
