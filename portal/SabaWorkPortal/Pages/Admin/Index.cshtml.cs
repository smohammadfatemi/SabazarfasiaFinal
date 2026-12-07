using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Admin;

[Authorize]
public sealed class IndexModel(PortalDbContext db, ICompanyScope companyScope) : PageModel
{
    public string CompanyName { get; private set; } = "";
    public int ActiveMembers { get; private set; }
    public int TotalRequests { get; private set; }
    public int ProjectCount { get; private set; }
    public int CustomerCount { get; private set; }
    public int OpportunityCount { get; private set; }
    public int CampaignCount { get; private set; }
    public int ActivityCount { get; private set; }
    public int CorrespondenceCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!User.IsInRole("SuperAdmin"))
        {
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var canManage = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(m => m.CompanyId == companyId && m.UserId == userId
                    && m.IsActive && m.Role == "CompanyAdmin", cancellationToken);
            if (!canManage)
                return Forbid();
        }

        CompanyName = await db.Companies.AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "شرکت فعال";

        ActiveMembers = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(m => m.CompanyId == companyId && m.IsActive, cancellationToken);
        TotalRequests = await db.ServiceRequests.CountAsync(cancellationToken);
        ProjectCount = await db.Projects.CountAsync(cancellationToken);
        CustomerCount = await db.CrmCustomers.CountAsync(cancellationToken);
        OpportunityCount = await db.CrmOpportunities.CountAsync(cancellationToken);
        CampaignCount = await db.CrmCampaigns.CountAsync(cancellationToken);
        ActivityCount = await db.ActivityLogs.CountAsync(cancellationToken);
        CorrespondenceCount = await db.CorrespondenceRecords.CountAsync(cancellationToken);

        return Page();
    }
}
