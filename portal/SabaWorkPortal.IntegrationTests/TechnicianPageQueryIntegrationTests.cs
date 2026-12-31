using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;
using Xunit;
namespace SabaWorkPortal.IntegrationTests;
public sealed class TechnicianPageQueryIntegrationTests
{
 private sealed class Scope(int? id) : ICompanyScope { public int? CompanyId { get; } = id; }
 private sealed class Temp : ITempDataProvider { public IDictionary<string, object> LoadTempData(HttpContext c) => new Dictionary<string, object>(); public void SaveTempData(HttpContext c, IDictionary<string, object> d) {} }
 [Fact] public async Task TechnicianDashboard_LoadQueryTranslatesAndExecutesOnSqlServer()
 {
  var cs=Environment.GetEnvironmentVariable("ConnectionStrings__Portal") ?? throw new InvalidOperationException("QA connection required.");
  var options=new DbContextOptionsBuilder<PortalDbContext>().UseSqlServer(cs).Options;
  await using var db=new PortalDbContext(options,new Scope(1));
  var model=new SabaWorkPortal.Pages.Technician.IndexModel(db);
  var http=new DefaultHttpContext();
  http.User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"technician-page-qa"),new Claim(ClaimTypes.Role,"SuperAdmin")],"TechnicianPageIntegration"));
  var ac=new ActionContext(http,new RouteData(),new PageActionDescriptor());
  model.PageContext=new PageContext(ac){ViewData=new ViewDataDictionary(new EmptyModelMetadataProvider(),model.ModelState)};
  model.TempData=new TempDataDictionary(http,new Temp()); model.Url=new UrlHelper(ac);
  var result=await model.OnGetAsync(); Assert.IsType<PageResult>(result); Assert.NotNull(model.Tickets); Assert.NotNull(model.Technicians);
 }
}