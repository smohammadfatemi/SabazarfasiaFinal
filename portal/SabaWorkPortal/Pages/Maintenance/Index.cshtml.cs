using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
namespace SabaWorkPortal.Pages.Maintenance;
[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
 public sealed record AssetRow(int Id,string Code,string Name,string? Location,MaintenanceAssetCriticality Criticality,MaintenanceStrategy Strategy);
 public sealed record PlanRow(int Id,int AssetId,string AssetCode,string Title,int IntervalDays,DateTime NextDueUtc,bool Active);
 public sealed record WorkRow(long Id,string Number,string AssetCode,string AssetName,MaintenanceStrategy Type,MaintenanceWorkOrderStatus Status,DateTime ScheduledUtc,decimal Downtime,decimal Labor,string? Cause);
 public IReadOnlyList<AssetRow> Assets {get;private set;}=[];
 public IReadOnlyList<PlanRow> Plans {get;private set;}=[];
 public IReadOnlyList<WorkRow> Orders {get;private set;}=[];
 public string? Notice {get;private set;}
 public int OverduePlans {get;private set;}
 public int OpenOrders {get;private set;}
 [BindProperty] public string AssetCode {get;set;}="";
 [BindProperty] public string AssetName {get;set;}="";
 [BindProperty] public int? ParentAssetId {get;set;}
 [BindProperty] public string? Manufacturer {get;set;}
 [BindProperty] public string? Model {get;set;}
 [BindProperty] public string? SerialNumber {get;set;}
 [BindProperty] public string? Location {get;set;}
 [BindProperty] public decimal? RatedCapacity {get;set;}
 [BindProperty] public string? CapacityUnit {get;set;}
 [BindProperty] public DateTime? InstalledDate {get;set;}
 [BindProperty] public string? ManualReference {get;set;}
 [BindProperty] public string? WarrantyReference {get;set;}
 [BindProperty] public DateTime? WarrantyEndsDate {get;set;}
 [BindProperty] public MaintenanceAssetCriticality Criticality {get;set;}=MaintenanceAssetCriticality.Medium;
 [BindProperty] public MaintenanceStrategy Strategy {get;set;}=MaintenanceStrategy.Preventive;
 [BindProperty] public int PlanAssetId {get;set;}
 [BindProperty] public string PlanTitle {get;set;}="";
 [BindProperty] public int IntervalDays {get;set;}=30;
 [BindProperty] public DateTime LastPerformedDate {get;set;}=DateTime.Today;
 [BindProperty] public string Checklist {get;set;}="";
 [BindProperty] public string? RequiredSkill {get;set;}
 [BindProperty] public string? RequiredTools {get;set;}
 [BindProperty] public string? SafetyRequirements {get;set;}
 [BindProperty] public int WorkAssetId {get;set;}
 [BindProperty] public int? WorkPlanId {get;set;}
 [BindProperty] public MaintenanceStrategy WorkType {get;set;}=MaintenanceStrategy.Corrective;
 [BindProperty] public DateTime ScheduledDate {get;set;}=DateTime.Today;
 [BindProperty] public string ResponsibleUserId {get;set;}="";
 [BindProperty] public long WorkOrderId {get;set;}
 [BindProperty] public decimal DowntimeMinutes {get;set;}
 [BindProperty] public decimal LaborMinutes {get;set;}
 [BindProperty] public string? FailureCause {get;set;}
 [BindProperty] public string? WorkPerformed {get;set;}
 [BindProperty] public string? SafetyNotes {get;set;}
 string UserId=>User.FindFirstValue(ClaimTypes.NameIdentifier)??"";
 int CompanyId=>db.CurrentCompanyId??0;
 async Task<string?> RoleAsync()=>CompanyId<=0||UserId==""?null:await db.CompanyMemberships.AsNoTracking().Where(x=>x.CompanyId==CompanyId&&x.UserId==UserId&&x.IsActive).Select(x=>x.Role).FirstOrDefaultAsync();
 async Task<bool> CanManageAsync(){var r=await RoleAsync();return User.IsInRole("SuperAdmin")||r is "CompanyAdmin" or "ProductionManager";}
 public async Task<IActionResult> OnGetAsync(){var r=await RoleAsync();if(!(User.IsInRole("SuperAdmin")||r is "CompanyAdmin" or "ProductionManager" or "WarehouseManager" or "QualityManager" or "CostAccountant"))return Forbid();Notice=TempData["MaintenanceNotice"] as string;await LoadAsync();return Page();}
 public async Task<IActionResult> OnPostCreateAssetAsync(){
  if(!await CanManageAsync())return Forbid();AssetCode=(AssetCode??"").Trim().ToUpperInvariant();AssetName=(AssetName??"").Trim();
  if(AssetCode.Length is <2 or >40||AssetName.Length is <2 or >160||(RatedCapacity.HasValue&&RatedCapacity.Value<=0)||!Enum.IsDefined(Criticality)||!Enum.IsDefined(Strategy)||(ParentAssetId.HasValue&&!await db.MaintenanceAssets.AnyAsync(x=>x.Id==ParentAssetId.Value)))return Invalid("کد، نام یا درجه بحرانی بودن دارایی معتبر نیست.");
  if(await db.MaintenanceAssets.AnyAsync(x=>x.AssetCode==AssetCode))return Invalid("کد دارایی در این شرکت تکراری است.");
  db.MaintenanceAssets.Add(new MaintenanceAsset{AssetCode=AssetCode,Name=AssetName,ParentAssetId=ParentAssetId,Manufacturer=Clean(Manufacturer,100),Model=Clean(Model,100),SerialNumber=Clean(SerialNumber,120),Location=Clean(Location,160),RatedCapacity=RatedCapacity,CapacityUnit=Clean(CapacityUnit,30),InstalledAtUtc=InstalledDate.HasValue?DateTime.SpecifyKind(InstalledDate.Value.Date,DateTimeKind.Utc):null,ManualReference=Clean(ManualReference,500),WarrantyReference=Clean(WarrantyReference,500),WarrantyEndsAtUtc=WarrantyEndsDate.HasValue?DateTime.SpecifyKind(WarrantyEndsDate.Value.Date,DateTimeKind.Utc):null,Criticality=Criticality,Strategy=Strategy,CreatedByUserId=UserId});await db.SaveChangesAsync();return RedirectNotice("شناسنامه دارایی ثبت شد.");
 }
 public async Task<IActionResult> OnPostCreatePlanAsync(){
  if(!await CanManageAsync())return Forbid();PlanTitle=(PlanTitle??"").Trim();Checklist=(Checklist??"").Trim();
  if(PlanTitle.Length is <3 or >160||IntervalDays is <1 or >3650||LastPerformedDate==default||Checklist.Length is <5 or >3000||!await db.MaintenanceAssets.AnyAsync(x=>x.Id==PlanAssetId&&x.IsActive))return Invalid("اطلاعات برنامه PM یا چک‌لیست معتبر نیست.");
  var last=DateTime.SpecifyKind(LastPerformedDate.Date,DateTimeKind.Utc);db.MaintenancePlans.Add(new MaintenancePlan{AssetId=PlanAssetId,Title=PlanTitle,IntervalDays=IntervalDays,LastPerformedAtUtc=last,NextDueAtUtc=last.AddDays(IntervalDays),Checklist=Checklist,RequiredSkill=Clean(RequiredSkill,500),RequiredTools=Clean(RequiredTools,1000),SafetyRequirements=Clean(SafetyRequirements,2000),CreatedByUserId=UserId});await db.SaveChangesAsync();return RedirectNotice("برنامه PM و موعد بعدی ثبت شد.");
 }
 public async Task<IActionResult> OnPostCreateWorkOrderAsync(){
  if(!await CanManageAsync())return Forbid();ResponsibleUserId=(ResponsibleUserId??"").Trim();
  if(!Enum.IsDefined(WorkType)||ResponsibleUserId.Length is <1 or >450||ScheduledDate==default||!await db.MaintenanceAssets.AnyAsync(x=>x.Id==WorkAssetId&&x.IsActive)||(WorkPlanId.HasValue&&!await db.MaintenancePlans.AnyAsync(x=>x.Id==WorkPlanId.Value&&x.AssetId==WorkAssetId&&x.IsActive)))return Invalid("مشخصات دستورکار معتبر نیست.");
  var no=$"MWO-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..30];db.MaintenanceWorkOrders.Add(new MaintenanceWorkOrder{WorkOrderNumber=no,AssetId=WorkAssetId,PlanId=WorkPlanId,WorkType=WorkType,ScheduledAtUtc=DateTime.SpecifyKind(ScheduledDate.Date,DateTimeKind.Utc),ResponsibleUserId=ResponsibleUserId,CreatedByUserId=UserId});await db.SaveChangesAsync();return RedirectNotice($"دستورکار {no} ایجاد شد.");
 }
 public async Task<IActionResult> OnPostStartAsync(long id){var r=await RoleAsync();if(!(User.IsInRole("SuperAdmin")||r is "CompanyAdmin" or "ProductionManager" or "WarehouseManager"))return Forbid();var w=await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x=>x.Id==id);if(w is null)return NotFound();if(w.Status!=MaintenanceWorkOrderStatus.Open)return Invalid("فقط دستورکار باز قابل شروع است.");w.Status=MaintenanceWorkOrderStatus.InProgress;w.StartedAtUtc=DateTime.UtcNow;await db.SaveChangesAsync();return RedirectNotice("دستورکار شروع شد.");}
 public async Task<IActionResult> OnPostCompleteAsync(){var r=await RoleAsync();if(!(User.IsInRole("SuperAdmin")||r is "CompanyAdmin" or "ProductionManager" or "WarehouseManager"))return Forbid();var w=await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x=>x.Id==WorkOrderId);if(w is null)return NotFound();if(w.Status!=MaintenanceWorkOrderStatus.InProgress||DowntimeMinutes<0||LaborMinutes<0||DowntimeMinutes>1000000||LaborMinutes>1000000||string.IsNullOrWhiteSpace(WorkPerformed)||WorkPerformed.Length>2000)return Invalid("زمان‌ها و شرح کار معتبر نیست یا دستورکار در حال اجرا نیست.");w.DowntimeMinutes=DowntimeMinutes;w.LaborMinutes=LaborMinutes;w.FailureCause=Clean(FailureCause,2000);w.WorkPerformed=Clean(WorkPerformed,2000);w.SafetyNotes=Clean(SafetyNotes,2000);w.Status=MaintenanceWorkOrderStatus.Completed;w.CompletedAtUtc=DateTime.UtcNow;w.ClosedByUserId=UserId;if(w.PlanId.HasValue){var p=await db.MaintenancePlans.SingleOrDefaultAsync(x=>x.Id==w.PlanId.Value);if(p!=null){p.LastPerformedAtUtc=DateTime.UtcNow;p.NextDueAtUtc=DateTime.UtcNow.Date.AddDays(p.IntervalDays);}}await db.SaveChangesAsync();return RedirectNotice("نتیجه کار، توقف و نفرساعت ثبت شد.");}
 IActionResult Invalid(string m)=>RedirectNotice(m);
 IActionResult RedirectNotice(string m){TempData["MaintenanceNotice"]=m;return RedirectToPage();}
 static string? Clean(string? s,int n){s=s?.Trim();return string.IsNullOrEmpty(s)?null:s[..Math.Min(s.Length,n)];}
 async Task LoadAsync(){Assets=await db.MaintenanceAssets.AsNoTracking().OrderBy(x=>x.AssetCode).Select(x=>new AssetRow(x.Id,x.AssetCode,x.Name,x.Location,x.Criticality,x.Strategy)).ToListAsync();Plans=await db.MaintenancePlans.AsNoTracking().Join(db.MaintenanceAssets.AsNoTracking(),p=>new{p.CompanyId,Id=p.AssetId},a=>new{a.CompanyId,Id=a.Id},(p,a)=>new PlanRow(p.Id,p.AssetId,a.AssetCode,p.Title,p.IntervalDays,p.NextDueAtUtc,p.IsActive)).OrderBy(x=>x.NextDueUtc).ToListAsync();Orders=await db.MaintenanceWorkOrders.AsNoTracking().Join(db.MaintenanceAssets.AsNoTracking(),w=>new{w.CompanyId,Id=w.AssetId},a=>new{a.CompanyId,Id=a.Id},(w,a)=>new WorkRow(w.Id,w.WorkOrderNumber,a.AssetCode,a.Name,w.WorkType,w.Status,w.ScheduledAtUtc,w.DowntimeMinutes,w.LaborMinutes,w.FailureCause)).OrderByDescending(x=>x.ScheduledUtc).Take(250).ToListAsync();OverduePlans=Plans.Count(x=>x.Active&&x.NextDueUtc.Date<DateTime.UtcNow.Date);OpenOrders=Orders.Count(x=>x.Status is MaintenanceWorkOrderStatus.Open or MaintenanceWorkOrderStatus.InProgress);}
}