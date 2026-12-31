using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.ForeignTrade;

[Authorize]
public sealed class IndexModel(
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        return Page();
    }
}