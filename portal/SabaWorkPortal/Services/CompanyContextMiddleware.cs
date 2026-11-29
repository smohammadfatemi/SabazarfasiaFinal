using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
namespace SabaWorkPortal.Services;
public sealed class CompanyContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if(context.User.Identity?.IsAuthenticated == true && int.TryParse(context.Request.Cookies["ActiveCompany"],out var companyId) && companyId>0)
        {
            var userId=context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if(!string.IsNullOrWhiteSpace(userId))
            {
                using var scope=context.RequestServices.CreateScope();
                var db=scope.ServiceProvider.GetRequiredService<PortalDbContext>();
                var allowed=await db.CompanyMemberships.AsNoTracking()
                    .AnyAsync(m=>m.UserId==userId && m.CompanyId==companyId && m.IsActive && m.Company!=null && m.Company.IsActive);
                if(allowed)
                {
                    var identity=context.User.Identity as ClaimsIdentity;
                    if(identity is not null && !identity.HasClaim("company_id",companyId.ToString()))
                    {
                        foreach(var existing in identity.FindAll("company_id").ToList()) identity.RemoveClaim(existing);
                        identity.AddClaim(new Claim("company_id",companyId.ToString()));
                    }
                }
            }
        }
        await next(context);
    }
}