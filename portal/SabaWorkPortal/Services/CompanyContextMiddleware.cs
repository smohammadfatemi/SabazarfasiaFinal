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
            foreach (var claim in identity.FindAll("company_id").ToList())
                identity.RemoveClaim(claim);
            foreach (var claim in identity.FindAll("company_name").ToList())
                identity.RemoveClaim(claim);
        }

        var path = context.Request.Path;
        var isCompanySelectionPage = path.StartsWithSegments("/Companies/Select", StringComparison.OrdinalIgnoreCase);
        var isAccountPage = path.StartsWithSegments("/Account", StringComparison.OrdinalIgnoreCase);
        var isErrorPage = path.StartsWithSegments("/Error", StringComparison.OrdinalIgnoreCase);

        var hasValidCompany = false;
        string? activeCompanyName = null;
        if (int.TryParse(context.Request.Cookies["ActiveCompany"], out var companyId) && companyId > 0)
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrWhiteSpace(userId))
            {
                // Validate membership and retrieve the company label in the same tenant-scoped lookup.
                await using var scope = context.RequestServices.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();

                activeCompanyName = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                    .Where(m => m.UserId == userId
                        && m.CompanyId == companyId
                        && m.IsActive
                        && m.Company != null
                        && m.Company.IsActive)
                    .Select(m => m.Company!.Name)
                    .FirstOrDefaultAsync();

                hasValidCompany = !string.IsNullOrWhiteSpace(activeCompanyName);

                if (hasValidCompany && context.User.Identity is ClaimsIdentity activeIdentity)
                {
                    activeIdentity.AddClaim(new Claim("company_id", companyId.ToString()));
                    activeIdentity.AddClaim(new Claim("company_name", activeCompanyName!));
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
            if (!isCompanySelectionPage && !isAccountPage && !isErrorPage)
            {
                context.Response.Redirect("/Companies/Select");
                return;
            }
        }

        await next(context);
    }
}
