using System.Security.Claims;using System.Data;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.Mvc.RazorPages;using Microsoft.EntityFrameworkCore;using SabaWorkPortal.Data;using SabaWorkPortal.Models;
namespace SabaWorkPortal.Pages.Warehouse;
[Authorize] public sealed class ReservationsModel(PortalDbContext db):PageModel{
 public sealed record Row(long Id,string Number,string Item,string Warehouse,decimal Qty,DateTime At,string Requester,string Status,decimal Returnable);public List<Row> Rows{get;private set;}=[];public bool CanManage{get;private set;}[BindProperty] public long ReservationId{get;set;} [BindProperty] public decimal ReturnQuantity{get;set;} [BindProperty] public string? ReturnReason{get;set;} public string JalaliLabel(DateTime d){var p=new System.Globalization.PersianCalendar();return p.GetYear(d)+"/"+p.GetMonth(d).ToString("00")+"/"+p.GetDayOfMonth(d).ToString("00")+" "+d.ToString("HH:mm");}
 private int C=>db.CurrentCompanyId??0;private string U=>User.FindFirstValue(ClaimTypes.NameIdentifier)??"";
 private async Task<bool> Staff()=>C>0&&U.Length>0&&await db.CompanyMemberships.AnyAsync(x=>x.CompanyId==C&&x.UserId==U&&x.IsActive&&x.Role=="WarehouseStaff");
 private async Task<bool> Manager()=>C>0&&U.Length>0&&(User.IsInRole("SuperAdmin")||await db.CompanyMemberships.AnyAsync(x=>x.CompanyId==C&&x.UserId==U&&x.IsActive&&(x.Role=="CompanyAdmin"||x.Role=="WarehouseManager")));
 public async Task<IActionResult> OnGetAsync(){CanManage=await Manager();if(!CanManage&&!await Staff())return Forbid();await Load();return Page();}
 public async Task<IActionResult> OnPostReleaseAsync(){if(!await Manager())return Forbid();await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);var x=await db.InventoryReservations.FirstOrDefaultAsync(x=>x.Id==ReservationId);if(x is null)return NotFound();if(x.Status!=InventoryReservationStatus.Active)return BadRequest();x.Status=InventoryReservationStatus.Released;x.ReleasedAtUtc=DateTime.UtcNow;x.ReleasedByUserId=U;await db.SaveChangesAsync();await tx.CommitAsync();return RedirectToPage();}
 public async Task<IActionResult> OnPostConsumeAsync(){
  if(!await Manager())return Forbid();
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
  var x=await db.InventoryReservations.Include(x=>x.InventoryRequest).FirstOrDefaultAsync(x=>x.Id==ReservationId);
  if(x is null)return NotFound();if(x.Status!=InventoryReservationStatus.Active)return BadRequest();
  var on=await db.InventoryMovements.Where(m=>m.InventoryItemId==x.InventoryItemId&&m.WarehouseLocationId==x.WarehouseLocationId)
   .SumAsync(m=>(decimal?)(m.Type==InventoryMovementType.Receipt||m.Type==InventoryMovementType.AdjustmentIncrease?m.Quantity:-m.Quantity))??0m;
  var allActive=await db.InventoryReservations.Where(r=>r.InventoryItemId==x.InventoryItemId&&r.WarehouseLocationId==x.WarehouseLocationId&&r.Status==InventoryReservationStatus.Active).SumAsync(r=>(decimal?)r.Quantity)??0m;
  if(on<allActive){await tx.RollbackAsync();TempData["Notice"]="موجودی دفتری برای مصرف کامل رزرو کافی نیست.";return RedirectToPage();}
  var now=DateTime.UtcNow;
  db.InventoryMovements.Add(new InventoryMovement{CompanyId=x.CompanyId,InventoryItemId=x.InventoryItemId,WarehouseLocationId=x.WarehouseLocationId,Type=InventoryMovementType.Issue,Quantity=x.Quantity,ReferenceNumber="RSV-"+x.Id.ToString(),Notes="مصرف رزرو درخواست "+(x.InventoryRequest?.RequestNumber??""),CreatedByUserId=U,OccurredAtUtc=now});
  x.Status=InventoryReservationStatus.Consumed;x.ConsumedAtUtc=now;
  await db.SaveChangesAsync();await tx.CommitAsync();return RedirectToPage();
 } public async Task<IActionResult> OnPostReturnAsync(){
  if(!await Manager())return Forbid();
  if(ReturnQuantity<=0m||ReturnQuantity!=decimal.Round(ReturnQuantity,6)||string.IsNullOrWhiteSpace(ReturnReason)||ReturnReason.Trim().Length<5||ReturnReason.Trim().Length>500){TempData["Notice"]="مقدار برگشت یا علت آن معتبر نیست.";return RedirectToPage();}
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
  var x=await db.InventoryReservations.FirstOrDefaultAsync(x=>x.Id==ReservationId);
  if(x is null)return NotFound();
  if(x.Status!=InventoryReservationStatus.Consumed){await tx.RollbackAsync();TempData["Notice"]="فقط رزروهای تحویل‌شده امکان ثبت برگشت دارند.";return RedirectToPage();}
  var prefix="RET-RSV-"+x.Id.ToString()+"-";
  var returned=await db.InventoryMovements.Where(m=>m.Type==InventoryMovementType.Receipt&&m.ReferenceNumber!=null&&m.ReferenceNumber.StartsWith(prefix)).SumAsync(m=>(decimal?)m.Quantity)??0m;
  var remaining=x.Quantity-returned;
  if(ReturnQuantity>remaining){await tx.RollbackAsync();TempData["Notice"]="مقدار برگشت از مانده تحویل‌شده بیشتر است.";return RedirectToPage();}
  var now=DateTime.UtcNow;
  db.InventoryMovements.Add(new InventoryMovement{CompanyId=x.CompanyId,InventoryItemId=x.InventoryItemId,WarehouseLocationId=x.WarehouseLocationId,Type=InventoryMovementType.Receipt,Quantity=ReturnQuantity,ReferenceNumber=prefix+Guid.NewGuid().ToString("N"),Notes="برگشت از مصرف؛ "+ReturnReason.Trim(),CreatedByUserId=U,OccurredAtUtc=now});
  await db.SaveChangesAsync();await tx.CommitAsync();
  TempData["Notice"]="برگشت از مصرف ثبت شد و موجودی انبار به‌روزرسانی شد.";
  return RedirectToPage();
 } private async Task Load(){
 var d=await db.InventoryReservations.AsNoTracking().Where(x=>x.Status==InventoryReservationStatus.Active||x.Status==InventoryReservationStatus.Consumed).Include(x=>x.InventoryRequest).Include(x=>x.InventoryRequestLine).ThenInclude(x=>x!.InventoryItem).Include(x=>x.WarehouseLocation).OrderBy(x=>x.ReservedAtUtc).Take(500).ToListAsync();
 var receipts=await db.InventoryMovements.AsNoTracking().Where(m=>m.Type==InventoryMovementType.Receipt&&m.ReferenceNumber!=null&&m.ReferenceNumber.StartsWith("RET-RSV-")).Select(m=>new{m.ReferenceNumber,m.Quantity}).ToListAsync();
 var returned=new Dictionary<long,decimal>();
 foreach(var m in receipts){var parts=m.ReferenceNumber!.Split('-');if(parts.Length>=4&&long.TryParse(parts[2],out var id))returned[id]=returned.GetValueOrDefault(id)+m.Quantity;}
 Rows=d.Select(x=>{var back=returned.GetValueOrDefault(x.Id);var rest=Math.Max(0m,x.Quantity-back);return new Row(x.Id,x.InventoryRequest?.RequestNumber??"",x.InventoryRequestLine?.InventoryItem?.Name??"",x.WarehouseLocation?.Name??"",x.Quantity,x.ReservedAtUtc,x.InventoryRequest?.RequesterUserId??"",x.Status==InventoryReservationStatus.Active?"فعال":"تحویل‌شده",rest);}).Where(x=>x.Status=="فعال"||x.Returnable>0m).ToList();
}
}