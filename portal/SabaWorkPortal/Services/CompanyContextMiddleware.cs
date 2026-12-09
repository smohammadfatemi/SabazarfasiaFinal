using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Services;

public sealed class CompanyContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var isAuthenticated = context.User.Identity?.IsAuthenticated == true;
        if (!isAuthenticated)
        {
            await next(context);
            return;
        }

        // Never trust a company claim restored from an old authentication ticket.
        if (context.User.Identity is ClaimsIdentity identity)
        {
            foreach (var claim in identity.FindAll("company_id").Concat(identity.FindAll("company_name")).ToList())
                identity.RemoveClaim(claim);
        }

        var path = context.Request.Path;
        var isCompanySelectionPage = path.StartsWithSegments("/Companies/Select", StringComparison.OrdinalIgnoreCase);
        var isAccountPage = path.StartsWithSegments("/Account", StringComparison.OrdinalIgnoreCase);
        var isErrorPage = path.StartsWithSegments("/Error", StringComparison.OrdinalIgnoreCase);
        var isSuperAdminCompanyManagement = context.User.IsInRole("SuperAdmin")
            && path.StartsWithSegments("/SuperAdmin/Companies", StringComparison.OrdinalIgnoreCase);

        var hasValidCompany = false;
        if (int.TryParse(context.Request.Cookies["ActiveCompany"], out var companyId) && companyId > 0)
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrWhiteSpace(userId))
            {
                // Validate the selected company against the current user's active membership on every request.
                await using var scope = context.RequestServices.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();

                string? companyName;
                if (context.User.IsInRole("SuperAdmin"))
                {
                    // Global administrators may enter any active company without a local membership.
                    // The company must still exist and be active; tenant filters remain scoped to this selection.
                    companyName = await db.Companies.IgnoreQueryFilters().AsNoTracking()
                        .Where(c => c.Id == companyId && c.IsActive)
                        .Select(c => c.Name)
                        .FirstOrDefaultAsync();
                }
                else
                {
                    companyName = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                        .Where(m => m.UserId == userId
                            && m.CompanyId == companyId
                            && m.IsActive
                            && m.Company != null
                            && m.Company.IsActive)
                        .Select(m => m.Company!.Name)
                        .FirstOrDefaultAsync();
                }

                hasValidCompany = companyName is not null;
                if (hasValidCompany && context.User.Identity is ClaimsIdentity activeIdentity)
                {
                    activeIdentity.AddClaim(new Claim("company_id", companyId.ToString()));
                    activeIdentity.AddClaim(new Claim("company_name", companyName!));
                }
            }
        }

        if (!hasValidCompany)
        {
            context.Response.Cookies.Delete("ActiveCompany", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = "/"
            });

            // Keep login/recovery and the company picker reachable, but block all operational pages
            // until a current, server-validated company context exists.
            if (!isCompanySelectionPage && !isAccountPage && !isErrorPage && !isSuperAdminCompanyManagement)
            {
                context.Response.Redirect("/Companies/Select");
                return;
            }
        }

        await next(context);
    }
}
