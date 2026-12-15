using System.Data;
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
 public sealed record PartRow(long WorkOrderId,string WorkOrderNumber,string ItemName,string LotCode,string LocationName,decimal Quantity,decimal UnitCost,string Currency,DateTime IssuedAtUtc);
 public sealed record KpiRow(int Id,string Code,string Name,string Formula,string Unit,string Boundary,string Source,string Frequency,string Owner,decimal? Target,decimal? Warning,bool Approved,bool Active);
 public sealed record ResponsibleUserOption(string Id,string DisplayName,string? UserName);
 public IReadOnlyList<AssetRow> Assets {get;private set;}=[];
 public IReadOnlyList<PlanRow> Plans {get;private set;}=[];
 public IReadOnlyList<WorkRow> Orders {get;private set;}=[];
 public IReadOnlyList<InventoryItem> SpareItems {get;private set;}=[];
 public IReadOnlyList<InventoryLot> SpareLots {get;private set;}=[];
 public IReadOnlyList<WarehouseLocation> SpareLocations {get;private set;}=[];
 public IReadOnlyList<PartRow> SpareIssues {get;private set;}=[];
 public IReadOnlyList<KpiRow> Kpis {get;private set;}=[];
 public IReadOnlyList<ResponsibleUserOption> ResponsibleUsers {get;private set;}=[];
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
 [BindProperty] public long SpareWorkOrderId {get;set;}
 [BindProperty] public int SpareItemId {get;set;}
 [BindProperty] public long SpareLotId {get;set;}
 [BindProperty] public int SpareLocationId {get;set;}
 [BindProperty] public decimal SpareQuantity {get;set;}
 [BindProperty] public string KpiCode {get;set;}="";
 [BindProperty] public string KpiName {get;set;}="";
 [BindProperty] public string KpiFormula {get;set;}="";
 [BindProperty] public string KpiUnit {get;set;}="";
 [BindProperty] public string KpiBoundary {get;set;}="";
 [BindProperty] public string KpiSource {get;set;}="";
 [BindProperty] public string KpiFrequency {get;set;}="";
 [BindProperty] public string KpiOwnerUserId {get;set;}="";
 [BindProperty] public decimal? KpiTarget {get;set;}
 [BindProperty] public decimal? KpiWarning {get;set;}
 [BindProperty] public int KpiId {get;set;}
 [BindProperty] public string? FailureMode {get;set;}
 [BindProperty] public string? FailureMechanism {get;set;}
 [BindProperty] public string? RootCauseCategory {get;set;}
 [BindProperty] public string? RootCauseAnalysis {get;set;}
 [BindProperty] public string? ImmediateAction {get;set;}
 [BindProperty] public string? CorrectiveAction {get;set;}
 [BindProperty] public string? PreventiveAction {get;set;}
 [BindProperty] public decimal ProductionImpactMinutes {get;set;}
 [BindProperty] public decimal? OperatingHoursAtFailure {get;set;}
 [BindProperty] public string? OperatingCounterUnit {get;set;}
 [BindProperty] public bool IsRepeatFailure {get;set;}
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
  if(CompanyId<=0||!await db.CompanyMemberships.AsNoTracking().AnyAsync(x=>x.CompanyId==CompanyId&&x.UserId==ResponsibleUserId&&x.IsActive))return Invalid("Invalid responsible user assignment.");
  if(WorkPlanId.HasValue&&await db.MaintenanceWorkOrders.AnyAsync(x=>x.CompanyId==CompanyId&&x.PlanId==WorkPlanId.Value&&(x.Status==MaintenanceWorkOrderStatus.Open||x.Status==MaintenanceWorkOrderStatus.InProgress)))return Invalid("An open or in-progress work order already exists for this preventive plan.");
  var no=$"MWO-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..30];db.MaintenanceWorkOrders.Add(new MaintenanceWorkOrder{WorkOrderNumber=no,AssetId=WorkAssetId,PlanId=WorkPlanId,WorkType=WorkType,ScheduledAtUtc=DateTime.SpecifyKind(ScheduledDate.Date,DateTimeKind.Utc),ResponsibleUserId=ResponsibleUserId,CreatedByUserId=UserId});await db.SaveChangesAsync();return RedirectNotice($"دستورکار {no} ایجاد شد.");
 }
 public async Task<IActionResult> OnPostStartAsync(long id)
{
  var r=await RoleAsync();
  if(!(User.IsInRole("SuperAdmin")||r is "CompanyAdmin" or "ProductionManager" or "WarehouseManager"))return Forbid();
  var w=await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x=>x.CompanyId==CompanyId&&x.Id==id);
  if(w is null)return NotFound();
  if(w.Status!=MaintenanceWorkOrderStatus.Open)return Invalid("Work order is not open.");
  var asset=await db.MaintenanceAssets.SingleOrDefaultAsync(x=>x.CompanyId==CompanyId&&x.Id==w.AssetId&&x.IsActive);
  if(asset is null)return NotFound();
  if(asset.OperationalStatus is not MaintenanceAssetOperationalStatus.InService and not MaintenanceAssetOperationalStatus.OutOfService)
    return Invalid("Asset is not released for maintenance work.");
  if(await db.MaintenanceWorkOrders.AnyAsync(x=>x.CompanyId==CompanyId&&x.AssetId==asset.Id&&x.Id!=w.Id&&
    (x.Status==MaintenanceWorkOrderStatus.Open||x.Status==MaintenanceWorkOrderStatus.InProgress)))
    return Invalid("Another open or in-progress work order already exists for this asset.");
  asset.OperationalStatus=MaintenanceAssetOperationalStatus.UnderMaintenance;
  w.Status=MaintenanceWorkOrderStatus.InProgress;
  w.StartedAtUtc=DateTime.UtcNow;
  await db.SaveChangesAsync();
  return RedirectNotice("Work order started.");
}
 public async Task<IActionResult> OnPostCompleteAsync()
 {
  var r=await RoleAsync();
  if(!(User.IsInRole("SuperAdmin")||r is "CompanyAdmin" or "ProductionManager" or "WarehouseManager"))return Forbid();
  var w=await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x=>x.Id==WorkOrderId);
  if(w is null)return NotFound();
  if(w.Status!=MaintenanceWorkOrderStatus.InProgress||DowntimeMinutes<0||LaborMinutes<0||DowntimeMinutes>1000000||LaborMinutes>1000000||ProductionImpactMinutes<0||ProductionImpactMinutes>1000000||OperatingHoursAtFailure<0||string.IsNullOrWhiteSpace(WorkPerformed)||WorkPerformed.Length>2000)
   return Invalid("زمان‌ها و شرح کار معتبر نیست یا دستورکار در حال اجرا نیست.");
  if(w.WorkType==MaintenanceStrategy.Corrective&&(string.IsNullOrWhiteSpace(FailureMode)||FailureMode.Trim().Length<3||string.IsNullOrWhiteSpace(RootCauseAnalysis)||RootCauseAnalysis.Trim().Length<5))
   return Invalid("برای دستورکار اصلاحی، حالت خرابی و تحلیل علت ریشه‌ای الزامی است.");
  if(OperatingHoursAtFailure.HasValue&&string.IsNullOrWhiteSpace(OperatingCounterUnit))
   return Invalid("برای ثبت عدد کارکرد تجهیز، واحد شمارنده الزامی است.");
  w.DowntimeMinutes=DowntimeMinutes;
  w.LaborMinutes=LaborMinutes;
  w.FailureCause=Clean(FailureCause,2000);
  w.FailureMode=Clean(FailureMode,160);
  w.FailureMechanism=Clean(FailureMechanism,160);
  w.RootCauseCategory=Clean(RootCauseCategory,120);
  w.RootCauseAnalysis=Clean(RootCauseAnalysis,3000);
  w.ImmediateAction=Clean(ImmediateAction,2000);
  w.CorrectiveAction=Clean(CorrectiveAction,2000);
  w.PreventiveAction=Clean(PreventiveAction,2000);
  w.ProductionImpactMinutes=ProductionImpactMinutes;
  w.OperatingHoursAtFailure=OperatingHoursAtFailure;
  w.OperatingCounterUnit=Clean(OperatingCounterUnit,20);
  w.IsRepeatFailure=IsRepeatFailure;
  w.WorkPerformed=Clean(WorkPerformed,2000);
  w.SafetyNotes=Clean(SafetyNotes,2000);
  w.Status=MaintenanceWorkOrderStatus.Completed;
  w.CompletedAtUtc=DateTime.UtcNow;
  w.ClosedByUserId=UserId;
  if(w.PlanId.HasValue){var p=await db.MaintenancePlans.SingleOrDefaultAsync(x=>x.Id==w.PlanId.Value);if(p!=null){p.LastPerformedAtUtc=DateTime.UtcNow;p.NextDueAtUtc=DateTime.UtcNow.Date.AddDays(p.IntervalDays);}}
  await db.SaveChangesAsync();
  return RedirectNotice("نتیجه کار، داده خرابی، اقدام اصلاحی/پیشگیرانه، توقف و نفرساعت ثبت شد.");
 }
 public async Task<IActionResult> OnPostIssueSparePartAsync()
 {
  var role=await RoleAsync();
  if(!(User.IsInRole("SuperAdmin")||role is "CompanyAdmin" or "ProductionManager" or "WarehouseManager" or "WarehouseStaff"))return Forbid();
  if(SpareQuantity<=0||SpareQuantity>999999999999m)return Invalid("مقدار قطعه یدکی معتبر نیست.");
  await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
  var work=await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x=>x.Id==SpareWorkOrderId&&x.Status==MaintenanceWorkOrderStatus.InProgress);
  var item=await db.InventoryItems.SingleOrDefaultAsync(x=>x.Id==SpareItemId&&x.IsActive);
  var lot=await db.InventoryLots.SingleOrDefaultAsync(x=>x.Id==SpareLotId&&x.InventoryItemId==SpareItemId&&x.QualityStatus==InventoryLotQualityStatus.Released);
  var location=await db.WarehouseLocations.SingleOrDefaultAsync(x=>x.Id==SpareLocationId&&x.IsActive);
  if(work is null||item is null||lot is null||location is null)return Invalid("دستورکار در حال اجرا، قلم، بچ آزادشده یا محل انبار معتبر نیست.");
  var movements=await db.InventoryMovements.Where(x=>x.InventoryItemId==item.Id&&x.InventoryLotId!=null).ToListAsync();
  var reservations=await db.ProductionMaterialReservations.Where(x=>x.ComponentItemId==item.Id&&x.WarehouseLocationId==location.Id&&x.Status==ProductionMaterialReservationStatus.Active).ToListAsync();
  decimal Balance(long lotId,int locationId)=>movements.Where(x=>x.InventoryLotId==lotId&&x.WarehouseLocationId==locationId)
   .Sum(x=>x.Type is InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease?x.Quantity:-x.Quantity)-reservations.Where(x=>x.InventoryLotId==lotId).Sum(x=>x.Quantity);
  var balance=Balance(lot.Id,location.Id);
  if(SpareQuantity>balance)return Invalid($"موجودی قطعه در محل انتخاب‌شده کافی نیست. مانده: {balance:N3} {item.Unit}.");
  var releasedLots=await db.InventoryLots.Where(x=>x.InventoryItemId==item.Id&&x.QualityStatus==InventoryLotQualityStatus.Released).ToListAsync();
  var available=releasedLots.Select(x=>new{Lot=x,Balance=Balance(x.Id,location.Id)}).Where(x=>x.Balance>0).ToList();
  var policy=await db.CompanyCostingPolicies.AsNoTracking().SingleOrDefaultAsync(x=>x.IsActive);
  var picking=policy?.PhysicalPickingMethod??InventoryPickingMethod.Manual;
  if(picking==InventoryPickingMethod.FIFO&&available.OrderBy(x=>x.Lot.ReceivedAtUtc).ThenBy(x=>x.Lot.Id).FirstOrDefault()?.Lot.Id!=lot.Id)
   return Invalid("روش برداشت FIFO فعال است؛ ابتدا قدیمی‌ترین بچ قابل‌مصرف در محل انتخاب‌شده باید برداشت شود.");
  if(picking==InventoryPickingMethod.FEFO&&available.OrderBy(x=>x.Lot.ExpiryDate??DateTime.MaxValue).ThenBy(x=>x.Lot.ReceivedAtUtc).ThenBy(x=>x.Lot.Id).FirstOrDefault()?.Lot.Id!=lot.Id)
   return Invalid("روش برداشت FEFO فعال است؛ ابتدا بچ با نزدیک‌ترین تاریخ انقضای قابل‌مصرف باید برداشت شود.");
  var now=DateTime.UtcNow;
  var movement=new InventoryMovement{InventoryItemId=item.Id,WarehouseLocationId=location.Id,InventoryLotId=lot.Id,Type=InventoryMovementType.Issue,Quantity=SpareQuantity,ReferenceNumber=work.WorkOrderNumber,Notes=$"مصرف قطعه یدکی دستورکار نگهداری تجهیز؛ {work.WorkOrderNumber}",CreatedByUserId=UserId,OccurredAtUtc=now};
  db.InventoryMovements.Add(movement);
  await db.SaveChangesAsync();
  db.MaintenanceWorkOrderParts.Add(new MaintenanceWorkOrderPart{WorkOrderId=work.Id,InventoryItemId=item.Id,InventoryLotId=lot.Id,WarehouseLocationId=location.Id,InventoryMovementId=movement.Id,Quantity=SpareQuantity,UnitCostSnapshot=lot.UnitCost,CurrencyCode=lot.CurrencyCode,IssuedAtUtc=now,IssuedByUserId=UserId});
  await db.SaveChangesAsync();
  await tx.CommitAsync();
  return RedirectNotice($"مصرف {SpareQuantity:N3} {item.Unit} از قطعه {item.Name} به دستورکار {work.WorkOrderNumber} متصل و موجودی انبار به‌روزرسانی شد.");
 }
 public async Task<IActionResult> OnPostCreateKpiAsync()
 {
  if(!await CanManageAsync())return Forbid();
  KpiCode=(KpiCode??"").Trim().ToUpperInvariant();
  KpiName=(KpiName??"").Trim();KpiFormula=(KpiFormula??"").Trim();KpiUnit=(KpiUnit??"").Trim();
  KpiBoundary=(KpiBoundary??"").Trim();KpiSource=(KpiSource??"").Trim();KpiFrequency=(KpiFrequency??"").Trim();KpiOwnerUserId=(KpiOwnerUserId??"").Trim();
  if(KpiCode.Length is <2 or >40||!KpiCode.All(c=>char.IsAsciiLetterOrDigit(c)||c is '-' or '_')||
   KpiName.Length is <3 or >160||KpiFormula.Length is <5 or >2000||KpiUnit.Length is <1 or >80||
   KpiBoundary.Length is <5 or >1000||KpiSource.Length is <3 or >300||KpiFrequency.Length is <2 or >60||
   KpiOwnerUserId.Length is <1 or >450||KpiTarget<0||KpiWarning<0)
   return Invalid("تعریف شاخص باید کد، نام، فرمول، واحد، مرز محاسبه، منبع، تناوب و مالک معتبر داشته باشد.");
  if(!await db.CompanyMemberships.AnyAsync(x=>x.CompanyId==CompanyId&&x.UserId==KpiOwnerUserId&&x.IsActive))
   return Invalid("مالک شاخص باید عضو فعال همین شرکت باشد.");
  if(await db.MaintenanceKpiDefinitions.AnyAsync(x=>x.Code==KpiCode))
   return Invalid("کد این شاخص در شرکت تکراری است.");
  db.MaintenanceKpiDefinitions.Add(new MaintenanceKpiDefinition{Code=KpiCode,Name=KpiName,Formula=KpiFormula,Unit=KpiUnit,CalculationBoundary=KpiBoundary,DataSource=KpiSource,Frequency=KpiFrequency,OwnerUserId=KpiOwnerUserId,TargetValue=KpiTarget,WarningThreshold=KpiWarning,CreatedByUserId=UserId});
  await db.SaveChangesAsync();
  return RedirectNotice("تعریف شاخص به‌صورت پیش‌نویس ثبت شد؛ تا تصویب مسئول مجاز وارد داشبورد نمی‌شود.");
 }
 public async Task<IActionResult> OnPostApproveKpiAsync()
 {
  var role=await RoleAsync();
  var hasApprovalRole=User.IsInRole("SuperAdmin")||role=="CompanyAdmin";
  if(!hasApprovalRole)return Forbid();
  var k=await db.MaintenanceKpiDefinitions.SingleOrDefaultAsync(x=>x.Id==KpiId);
  if(k is null)return NotFound();
  if(k.IsApproved)return Invalid("این شناسنامه قبلاً تصویب شده است.");
  if(!MaintenanceKpiApprovalRules.CanApprove(k.CreatedByUserId,k.OwnerUserId,UserId,hasApprovalRole))
   return Invalid("تصویب شاخص باید توسط مدیر مجاز و فردی غیر از ایجادکننده و مالک شاخص انجام شود.");
  if(string.IsNullOrWhiteSpace(k.Formula)||string.IsNullOrWhiteSpace(k.Unit)||string.IsNullOrWhiteSpace(k.CalculationBoundary)||
   string.IsNullOrWhiteSpace(k.DataSource)||string.IsNullOrWhiteSpace(k.Frequency)||string.IsNullOrWhiteSpace(k.OwnerUserId)||
   !k.TargetValue.HasValue||!k.WarningThreshold.HasValue)
   return Invalid("تصویب شاخص ممکن نیست؛ فرمول، واحد، مرز، منبع، تناوب، مالک، هدف و حد هشدار باید تکمیل باشند.");
  if(!await db.CompanyMemberships.AnyAsync(x=>x.CompanyId==CompanyId&&x.UserId==k.OwnerUserId&&x.IsActive))
   return Invalid("مالک شاخص دیگر عضو فعال این شرکت نیست.");
  k.IsApproved=true;k.ApprovedByUserId=UserId;k.ApprovedAtUtc=DateTime.UtcNow;
  await db.SaveChangesAsync();
  return RedirectNotice("تعریف شاخص تصویب شد. محاسبه مقدار واقعی همچنان منوط به اعتبارسنجی منبع داده است.");
 }
 IActionResult Invalid(string m)=>RedirectNotice(m);
 IActionResult RedirectNotice(string m){TempData["MaintenanceNotice"]=m;return RedirectToPage();}
 static string? Clean(string? s,int n){s=s?.Trim();return string.IsNullOrEmpty(s)?null:s[..Math.Min(s.Length,n)];}
 async Task LoadAsync()
 {
  Assets=await db.MaintenanceAssets.AsNoTracking().OrderBy(x=>x.AssetCode).Select(x=>new AssetRow(x.Id,x.AssetCode,x.Name,x.Location,x.Criticality,x.Strategy)).ToListAsync();
  ResponsibleUsers=await (from m in db.CompanyMemberships.AsNoTracking()
   join u in db.Users.AsNoTracking() on m.UserId equals u.Id
   where m.CompanyId==CompanyId&&m.IsActive
   orderby u.DisplayName,u.UserName
   select new ResponsibleUserOption(u.Id,u.DisplayName,u.UserName)).ToListAsync();
  Plans=await db.MaintenancePlans.AsNoTracking().Join(db.MaintenanceAssets.AsNoTracking(),p=>new{p.CompanyId,Id=p.AssetId},a=>new{a.CompanyId,Id=a.Id},(p,a)=>new{Plan=p,Asset=a}).OrderBy(x=>x.Plan.NextDueAtUtc).ThenBy(x=>x.Plan.Id).Select(x=>new PlanRow(x.Plan.Id,x.Plan.AssetId,x.Asset.AssetCode,x.Plan.Title,x.Plan.IntervalDays,x.Plan.NextDueAtUtc,x.Plan.IsActive)).ToListAsync();
  Orders=await db.MaintenanceWorkOrders.AsNoTracking().Join(db.MaintenanceAssets.AsNoTracking(),w=>new{w.CompanyId,Id=w.AssetId},a=>new{a.CompanyId,Id=a.Id},(w,a)=>new{WorkOrder=w,Asset=a}).OrderByDescending(x=>x.WorkOrder.ScheduledAtUtc).ThenByDescending(x=>x.WorkOrder.Id).Take(250).Select(x=>new WorkRow(x.WorkOrder.Id,x.WorkOrder.WorkOrderNumber,x.Asset.AssetCode,x.Asset.Name,x.WorkOrder.WorkType,x.WorkOrder.Status,x.WorkOrder.ScheduledAtUtc,x.WorkOrder.DowntimeMinutes,x.WorkOrder.LaborMinutes,x.WorkOrder.FailureCause)).ToListAsync();
  SpareItems=await db.InventoryItems.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Sku).Take(500).ToListAsync();
  SpareLots=await db.InventoryLots.AsNoTracking().Where(x=>x.QualityStatus==InventoryLotQualityStatus.Released).OrderByDescending(x=>x.ReceivedAtUtc).Take(1000).ToListAsync();
  SpareLocations=await db.WarehouseLocations.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Code).ToListAsync();
  SpareIssues=await (from p in db.MaintenanceWorkOrderParts.AsNoTracking()
   join w in db.MaintenanceWorkOrders.AsNoTracking() on new{p.CompanyId,Id=p.WorkOrderId} equals new{w.CompanyId,Id=w.Id}
   join i in db.InventoryItems.AsNoTracking() on new{p.CompanyId,Id=p.InventoryItemId} equals new{i.CompanyId,Id=i.Id}
   join l in db.InventoryLots.AsNoTracking() on new{p.CompanyId,p.InventoryItemId,Id=p.InventoryLotId} equals new{l.CompanyId,l.InventoryItemId,Id=l.Id}
   join loc in db.WarehouseLocations.AsNoTracking() on new{p.CompanyId,Id=p.WarehouseLocationId} equals new{loc.CompanyId,Id=loc.Id}
   orderby p.IssuedAtUtc descending
   select new PartRow(p.WorkOrderId,w.WorkOrderNumber,i.Name,l.LotCode,loc.Name,p.Quantity,p.UnitCostSnapshot,p.CurrencyCode,p.IssuedAtUtc)).Take(250).ToListAsync();
  Kpis=await db.MaintenanceKpiDefinitions.AsNoTracking().OrderBy(x=>x.Code)
   .Select(x=>new KpiRow(x.Id,x.Code,x.Name,x.Formula,x.Unit,x.CalculationBoundary,x.DataSource,x.Frequency,x.OwnerUserId,x.TargetValue,x.WarningThreshold,x.IsApproved,x.IsActive)).ToListAsync();
  OverduePlans=Plans.Count(x=>x.Active&&x.NextDueUtc.Date<DateTime.UtcNow.Date);
  OpenOrders=Orders.Count(x=>x.Status is MaintenanceWorkOrderStatus.Open or MaintenanceWorkOrderStatus.InProgress);
 }
}
