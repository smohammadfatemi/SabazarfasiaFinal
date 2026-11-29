using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Services;

public sealed class CompanyContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // Remove any stale or untrusted company context before validating the browser's selection.
        if (context.User.Identity is ClaimsIdentity identity && context.User.Identity.IsAuthenticated)
        {
            foreach (var claim in identity.FindAll("company_id").ToList())
                identity.RemoveClaim(claim);
        }

        if (context.User.Identity?.IsAuthenticated == true
            && int.TryParse(context.Request.Cookies["ActiveCompany"], out var companyId)
            && companyId > 0)
        {
            var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrWhiteSpace(userId))
            {
                using var scope = context.RequestServices.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<PortalDbContext>();

                // Membership validation intentionally checks membership independent of tenant filters.
                var allowed = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                    .AnyAsync(m => m.UserId == userId
                        && m.CompanyId == companyId
                        && m.IsActive
                        && m.Company != null
                        && m.Company.IsActive);

                if (allowed && context.User.Identity is ClaimsIdentity activeIdentity)
                    activeIdentity.AddClaim(new Claim("company_id", companyId.ToString()));
                else
                    context.Response.Cookies.Delete("ActiveCompany");
            }
        }
        else if (context.User.Identity?.IsAuthenticated == true)
        {
            context.Response.Cookies.Delete("ActiveCompany");
        }

        await next(context);
    }
}
