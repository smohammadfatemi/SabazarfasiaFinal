using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
namespace SabaWorkPortal.Pages.Warehouse;
[Authorize]
public sealed class StocktakeModel(PortalDbContext db) : PageModel
{
 public sealed record CountRow(long Id,int ItemId,string Sku,string Name,string Unit,decimal Book,decimal? Counted,string? Notes);
 public List<WarehouseLocation> Locations {get;private set;}=[];
 public List<InventoryCount> Counts {get;private set;}=[];
 public List<CountRow> Lines {get;private set;}=[];
 public InventoryCount? Selected {get;private set;}
 public bool CanApprove {get;private set;}
 [BindProperty] public int LocationId {get;set;}
 [BindProperty] public int CountId {get;set;}
 [BindProperty] public long LineId {get;set;}
 [BindProperty] public decimal CountedQuantity {get;set;}
 [BindProperty] public string? LineNotes {get;set;}
 [BindProperty] public string? CountNotes {get;set;}
 private string UserId=>User.FindFirstValue(ClaimTypes.NameIdentifier)??"";
 private async Task<string?> RoleAsync()=>string.IsNullOrWhiteSpace(UserId)||db.CurrentCompanyId is not >0?null:await db.CompanyMemberships.AsNoTracking().Where(x=>x.CompanyId==db.CurrentCompanyId&&x.UserId==UserId&&x.IsActive).Select(x=>x.Role).FirstOrDefaultAsync();
 private bool CanOperate(string? r)=>User.IsInRole("SuperAdmin")||r is "CompanyAdmin" or "WarehouseManager" or "WarehouseStaff";
 private bool CanManage(string? r)=>User.IsInRole("SuperAdmin")||r is "CompanyAdmin" or "WarehouseManager";
 public async Task<IActionResult> OnGetAsync(int? id)
 {
  var role=await RoleAsync();if(role is null)return Forbid();CanApprove=CanManage(role);await LoadLists();
  if(id is null)return Page();
  Selected=await db.InventoryCounts.AsNoTracking().Include(x=>x.WarehouseLocation).FirstOrDefaultAsync(x=>x.Id==id);
  if(Selected is null)return NotFound();CountId=Selected.Id;
  Lines=await(from line in db.InventoryCountLines.AsNoTracking() join item in db.InventoryItems.AsNoTracking() on new{line.CompanyId,Id=line.InventoryItemId} equals new{item.CompanyId,item.Id} where line.InventoryCountId==Selected.Id orderby item.Name select new CountRow(line.Id,item.Id,item.Sku,item.Name,item.Unit,line.BookQuantity,line.CountedQuantity,line.Notes)).ToListAsync();
  return Page();
 }
 public async Task<IActionResult> OnPostCreateAsync()
 {
  var role=await RoleAsync();if(role is null||!CanOperate(role))return Forbid();
  if(LocationId<=0||CountNotes?.Trim().Length>1000||!await db.WarehouseLocations.AnyAsync(x=>x.Id==LocationId&&x.IsActive)){ModelState.AddModelError("","اطلاعات انبارگردانی معتبر نیست.");await LoadLists();return Page();}
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  if(await db.InventoryCounts.AnyAsync(x=>x.WarehouseLocationId==LocationId&&x.Status==InventoryCountStatus.Draft)){TempData["Notice"]="برای این انبار یک برگه شمارش باز وجود دارد؛ ابتدا همان را تکمیل یا لغو کنید.";return RedirectToPage();}
  var now=DateTime.UtcNow;var count=new InventoryCount{CompanyId=db.CurrentCompanyId!.Value,WarehouseLocationId=LocationId,CountNumber="IC-"+now.ToString("yyyyMMdd-HHmmssfff"),Notes=CountNotes?.Trim(),CreatedByUserId=UserId,CreatedAtUtc=now};
  var balances=await db.InventoryMovements.AsNoTracking().Where(x=>x.WarehouseLocationId==LocationId).GroupBy(x=>x.InventoryItemId).Select(g=>new{ItemId=g.Key,Qty=g.Sum(x=>x.Type==InventoryMovementType.Receipt||x.Type==InventoryMovementType.AdjustmentIncrease?x.Quantity:-x.Quantity)}).ToListAsync();
  var activeItems=await db.InventoryItems.AsNoTracking().Where(x=>x.IsActive).Select(x=>x.Id).ToListAsync();var byItem=balances.ToDictionary(x=>x.ItemId,x=>x.Qty);
  count.Lines=activeItems.Select(itemId=>new InventoryCountLine{CompanyId=count.CompanyId,InventoryItemId=itemId,BookQuantity=byItem.GetValueOrDefault(itemId)}).ToList();
  db.InventoryCounts.Add(count);await db.SaveChangesAsync();await tx.CommitAsync();TempData["Notice"]="برگه انبارگردانی ایجاد شد.";return RedirectToPage(new{id=count.Id});
 }
 public async Task<IActionResult> OnPostSaveLineAsync()
 {
  var role=await RoleAsync();if(role is null||!CanOperate(role))return Forbid();
  var line=await db.InventoryCountLines.Include(x=>x.InventoryCount).FirstOrDefaultAsync(x=>x.Id==LineId&&x.InventoryCountId==CountId);if(line is null)return NotFound();
  if(line.InventoryCount!.Status!=InventoryCountStatus.Draft||CountedQuantity<0||CountedQuantity!=decimal.Round(CountedQuantity,6)||LineNotes?.Trim().Length>500){TempData["Notice"]="مقدار شمارش یا وضعیت برگه معتبر نیست.";return RedirectToPage(new{id=CountId});}
  line.CountedQuantity=CountedQuantity;line.Notes=LineNotes?.Trim();await db.SaveChangesAsync();TempData["Notice"]="شمارش ردیف ذخیره شد.";return RedirectToPage(new{id=CountId});
 }
 public async Task<IActionResult> OnPostApproveAsync()
 {
  var role=await RoleAsync();if(role is null||!CanManage(role))return Forbid();
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var count=await db.InventoryCounts.Include(x=>x.Lines).FirstOrDefaultAsync(x=>x.Id==CountId);if(count is null)return NotFound();
  if(count.Status!=InventoryCountStatus.Draft||count.Lines.Count==0||count.Lines.Any(x=>x.CountedQuantity is null)){TempData["Notice"]="ابتدا شمارش تمام ردیف‌ها را تکمیل کنید.";return RedirectToPage(new{id=CountId});}
  if(await db.InventoryMovements.AnyAsync(x=>x.WarehouseLocationId==count.WarehouseLocationId&&x.OccurredAtUtc>count.CreatedAtUtc)){await tx.RollbackAsync();TempData["Notice"]="پس از شروع شمارش، گردش جدیدی در این انبار ثبت شده است؛ این برگه را لغو و شمارش تازه ایجاد کنید.";return RedirectToPage(new{id=CountId});}
  foreach(var line in count.Lines){var variance=line.CountedQuantity!.Value-line.BookQuantity;if(variance==0)continue;if(variance<0){var reserved=await db.InventoryReservations.Where(x=>x.InventoryItemId==line.InventoryItemId&&x.WarehouseLocationId==count.WarehouseLocationId&&x.Status==InventoryReservationStatus.Active).SumAsync(x=>(decimal?)x.Quantity)??0m;if(line.CountedQuantity.Value<reserved){await tx.RollbackAsync();TempData["Notice"]="مقدار شمارش‌شده از موجودی رزروشده کمتر است؛ ابتدا رزروها را تعیین تکلیف کنید.";return RedirectToPage(new{id=CountId});}}db.InventoryMovements.Add(new InventoryMovement{CompanyId=count.CompanyId,InventoryItemId=line.InventoryItemId,WarehouseLocationId=count.WarehouseLocationId,Type=variance>0?InventoryMovementType.AdjustmentIncrease:InventoryMovementType.AdjustmentDecrease,Quantity=Math.Abs(variance),ReferenceNumber=count.CountNumber+"-"+line.Id,Notes="اصلاح ناشی از انبارگردانی",CreatedByUserId=UserId,OccurredAtUtc=DateTime.UtcNow});}
  count.Status=InventoryCountStatus.Approved;count.ApprovedByUserId=UserId;count.ApprovedAtUtc=DateTime.UtcNow;await db.SaveChangesAsync();await tx.CommitAsync();TempData["Notice"]="انبارگردانی تأیید و مغایرت‌ها ثبت شد.";return RedirectToPage(new{id=CountId});
 }
 public async Task<IActionResult> OnPostCancelAsync()
 {
  var role=await RoleAsync();if(role is null||!CanManage(role))return Forbid();
  var count=await db.InventoryCounts.FirstOrDefaultAsync(x=>x.Id==CountId);if(count is null)return NotFound();
  if(count.Status==InventoryCountStatus.Draft){count.Status=InventoryCountStatus.Cancelled;await db.SaveChangesAsync();TempData["Notice"]="برگه انبارگردانی لغو شد.";}
  return RedirectToPage();
 } private async Task LoadLists(){Locations=await db.WarehouseLocations.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).ToListAsync();Counts=await db.InventoryCounts.AsNoTracking().Include(x=>x.WarehouseLocation).OrderByDescending(x=>x.CreatedAtUtc).Take(100).ToListAsync();}
}