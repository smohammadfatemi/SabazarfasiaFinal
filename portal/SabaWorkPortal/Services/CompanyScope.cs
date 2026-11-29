using System.Security.Claims;
namespace SabaWorkPortal.Services;
public interface ICompanyScope { int? CompanyId { get; } }
public sealed class CompanyScope(IHttpContextAccessor accessor) : ICompanyScope
{
    public int? CompanyId
    {
        get
        {
            var context=accessor.HttpContext;
            if(context?.User?.Identity?.IsAuthenticated != true) return null;
            if(!int.TryParse(context.User.FindFirst("company_id")?.Value,out var id) || id<=0) return null;
            return id;
        }
    }
}
