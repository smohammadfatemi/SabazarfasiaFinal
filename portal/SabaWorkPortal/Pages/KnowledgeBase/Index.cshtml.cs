using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
namespace SabaWorkPortal.Pages.KnowledgeBase;
[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
 public IReadOnlyList<KnowledgeArticle> Articles {get;private set;}=[];
 public IReadOnlyList<string> Categories {get;private set;}=[];
 public IReadOnlyList<KnowledgeArticle> DraftArticles {get;private set;}=[];
 public bool CanManage {get;private set;}
 [BindProperty(SupportsGet=true)] public string? Search {get;set;}
 [BindProperty(SupportsGet=true)] public string? Category {get;set;}
 public async Task OnGetAsync(CancellationToken ct)
 {
  var companyId=db.CurrentCompanyId; var userId=User.FindFirstValue(ClaimTypes.NameIdentifier);
  if(companyId is null||string.IsNullOrWhiteSpace(userId))return;
  CanManage=User.IsInRole("SuperAdmin")||await db.CompanyMemberships.AsNoTracking().AnyAsync(x=>x.CompanyId==companyId&&x.UserId==userId&&x.IsActive&&x.Role=="CompanyAdmin",ct);
  DraftArticles=CanManage?await db.KnowledgeArticles.AsNoTracking().Where(x=>!x.IsPublished).OrderByDescending(x=>x.UpdatedAtUtc).Take(100).ToListAsync(ct):[];
  var q=db.KnowledgeArticles.AsNoTracking().Where(x=>x.IsPublished);
  Categories=await q.Select(x=>x.Category).Distinct().OrderBy(x=>x).ToListAsync(ct);
  if(!string.IsNullOrWhiteSpace(Category))q=q.Where(x=>x.Category==Category.Trim());
  if(!string.IsNullOrWhiteSpace(Search)){var t=Search.Trim();q=q.Where(x=>x.Title.Contains(t)||x.Summary.Contains(t)||x.Content.Contains(t)||x.Tags.Contains(t)||x.Category.Contains(t));}
  Articles=await q.OrderByDescending(x=>x.IsPinned).ThenByDescending(x=>x.UpdatedAtUtc).Take(100).ToListAsync(ct);
 }
}