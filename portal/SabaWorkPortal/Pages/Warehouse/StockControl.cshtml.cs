using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
namespace SabaWorkPortal.Pages.Warehouse;
[Authorize]
public sealed class StockControlModel(PortalDbContext db) : PageModel
{
 public sealed record StockRow(int Id,string Sku,string Name,string Unit,decimal OnHand,decimal ReorderPoint,decimal? Minimum,decimal? Maximum);
 public IReadOnlyList<StockRow> Rows {get;private set;}=[];
 [BindProperty] public int ItemId {get;set;}
 [BindProperty] public decimal ReorderPoint {get;set;}
 [BindProperty] public decimal? MinimumStockLevel {get;set;}
 [BindProperty] public decimal? MaximumStockLevel {get;set;}
 public string? Notice {get;private set;}
 private string UserId=>User.FindFirstValue(ClaimTypes.NameIdentifier)??"";
 private async Task<bool> IsManagerAsync()=>db.CurrentCompanyId is >0 && UserId.Length>0 &&
 (User.IsInRole("SuperAdmin")||await db.CompanyMemberships.AnyAsync(x=>x.CompanyId==db.CurrentCompanyId&&x.UserId==UserId&&x.IsActive&&(x.Role=="CompanyAdmin"||x.Role=="WarehouseManager")));
 public async Task<IActionResult> OnGetAsync(){if(!await IsManagerAsync())return Forbid();await LoadAsync();Notice=TempData["Notice"] as string;return Page();}
 public async Task<IActionResult> OnPostSaveAsync(){
  if(!await IsManagerAsync())return Forbid();
  if(ReorderPoint<0||MinimumStockLevel<0||MaximumStockLevel<0||(MinimumStockLevel.HasValue&&MaximumStockLevel.HasValue&&MaximumStockLevel<MinimumStockLevel)){
   ModelState.AddModelError("","مقادیر باید نامنفی باشند و سقف موجودی از کف موجودی کمتر نباشد.");await LoadAsync();return Page();}
  var item=await db.InventoryItems.FirstOrDefaultAsync(x=>x.Id==ItemId&&x.IsActive);if(item is null)return NotFound();
  item.ReorderPoint=ReorderPoint;item.MinimumStockLevel=MinimumStockLevel;item.MaximumStockLevel=MaximumStockLevel;
  await db.SaveChangesAsync();TempData["Notice"]="حدود کنترل موجودی ذخیره شد.";return RedirectToPage();}
 private async Task LoadAsync(){
  var items=await db.InventoryItems.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).Take(1000).ToListAsync();
  var balances=await db.InventoryMovements.AsNoTracking().GroupBy(x=>x.InventoryItemId).Select(g=>new{ItemId=g.Key,
   Inbound=g.Where(x=>x.Type==InventoryMovementType.Receipt||x.Type==InventoryMovementType.AdjustmentIncrease).Sum(x=>(decimal?)x.Quantity)??0m,
   Outbound=g.Where(x=>x.Type==InventoryMovementType.Issue||x.Type==InventoryMovementType.AdjustmentDecrease).Sum(x=>(decimal?)x.Quantity)??0m})
   .ToDictionaryAsync(x=>x.ItemId,x=>x.Inbound-x.Outbound);
  Rows=items.Select(x=>new StockRow(x.Id,x.Sku,x.Name,x.Unit,balances.GetValueOrDefault(x.Id),x.ReorderPoint,x.MinimumStockLevel,x.MaximumStockLevel)).ToList();}
}