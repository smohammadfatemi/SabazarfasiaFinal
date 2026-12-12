using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Procurement;

[Authorize]
public sealed class RequestsModel(PortalDbContext db) : PageModel
{
    public sealed record ItemOption(int Id,string Sku,string Name,string Unit);
    public sealed record RequestRow(int Id,string Number,string Purpose,string Requester,DateTime RequiredBy,PurchaseRequestStatus Status,int Lines);
    public IReadOnlyList<ItemOption> Items { get; private set; } = [];
    public IReadOnlyList<RequestRow> Requests { get; private set; } = [];
    public string? Notice { get; private set; }
    [BindProperty] public string Purpose { get; set; } = "";
    [BindProperty] public string? Justification { get; set; }
    [BindProperty] public string? CostCenterCode { get; set; }
    [BindProperty] public DateTime RequiredByDate { get; set; } = DateTime.Today.AddDays(7);
    [BindProperty] public int? InventoryItemId { get; set; }
    [BindProperty] public string ItemDescription { get; set; } = "";
    [BindProperty] public string Unit { get; set; } = "";
    [BindProperty] public decimal RequestedQuantity { get; set; }
    [BindProperty] public decimal? EstimatedUnitPrice { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "IRR";
    [BindProperty] public string? TechnicalSpecification { get; set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;

    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x=>x.CompanyId==CompanyId && x.UserId==UserId && x.IsActive).Select(x=>x.Role).FirstOrDefaultAsync();
    private bool IsManager(string? role) => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProcurementManager" or "FinanceManager";
    private async Task<IActionResult> LoadPageAsync()
    {
        Items=await db.InventoryItems.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Sku).Select(x=>new ItemOption(x.Id,x.Sku,x.Name,x.Unit)).ToListAsync();
        Requests=await db.PurchaseRequests.AsNoTracking().OrderByDescending(x=>x.CreatedAtUtc)
            .Select(x=>new RequestRow(x.Id,x.RequestNumber,x.Purpose,x.RequesterUserId,x.RequiredByDate,x.Status,x.Lines.Count)).ToListAsync();
        return Page();
    }
    public async Task<IActionResult> OnGetAsync()
    {
        var role=await RoleAsync();
        if(role is null || !(IsManager(role) || role is "ProductionManager" or "WarehouseManager" or "WarehouseStaff")) return Forbid();
        Notice=TempData["ProcurementRequestNotice"] as string;
        return await LoadPageAsync();
    }
    public async Task<IActionResult> OnPostCreateAsync()
    {
        var role=await RoleAsync();
        if(role is null || !(IsManager(role) || role is "ProductionManager" or "WarehouseManager" or "WarehouseStaff")) return Forbid();
        Purpose=(Purpose??"").Trim(); ItemDescription=(ItemDescription??"").Trim(); Unit=(Unit??"").Trim().ToUpperInvariant(); CurrencyCode=(CurrencyCode??"").Trim().ToUpperInvariant();
        if(CompanyId<=0 || Purpose.Length is <3 or >300 || ItemDescription.Length is <2 or >240 || Unit.Length is <1 or >30 ||
           RequestedQuantity<=0 || RequestedQuantity>1000000000m || (EstimatedUnitPrice.HasValue && EstimatedUnitPrice.Value<0) ||
           CurrencyCode.Length!=3 || RequiredByDate.Date<DateTime.Today)
            return await InvalidAsync("Check the purpose, required date, item, unit, quantity, price and currency.");
        if(InventoryItemId.HasValue)
        {
            var item=await db.InventoryItems.SingleOrDefaultAsync(x=>x.Id==InventoryItemId.Value && x.IsActive);
            if(item is null || !string.Equals(item.Unit,Unit,StringComparison.OrdinalIgnoreCase))
                return await InvalidAsync("Selected inventory item is unavailable or its unit does not match.");
            if(ItemDescription.Length==0) ItemDescription=item.Name;
        }
        var now=DateTime.UtcNow;
        var request=new PurchaseRequest {
            RequestNumber=$"PR-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..27],
            RequesterUserId=UserId,OwnerUserId=UserId,Purpose=Purpose,
            Justification=Clean(Justification,2000),CostCenterCode=Clean(CostCenterCode,40),
            RequiredByDate=DateTime.SpecifyKind(RequiredByDate.Date,DateTimeKind.Utc),
            Status=PurchaseRequestStatus.Draft,CreatedAtUtc=now,UpdatedAtUtc=now
        };
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.PurchaseRequests.Add(request);
        await db.SaveChangesAsync();
        db.PurchaseRequestLines.Add(new PurchaseRequestLine {
            CompanyId=CompanyId,PurchaseRequestId=request.Id,LineNumber=1,InventoryItemId=InventoryItemId,
            ItemDescription=ItemDescription,Unit=Unit,RequestedQuantity=RequestedQuantity,
            EstimatedUnitPrice=EstimatedUnitPrice,CurrencyCode=CurrencyCode,
            TechnicalSpecification=Clean(TechnicalSpecification,1000)
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["ProcurementRequestNotice"]=$"Draft {request.RequestNumber} created. Submit it for approval when ready.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostSubmitAsync(int id)
    {
        var role=await RoleAsync(); if(role is null) return Forbid();
        var request=await db.PurchaseRequests.SingleOrDefaultAsync(x=>x.Id==id);
        if(request is null) return NotFound();
        if(request.RequesterUserId!=UserId && request.OwnerUserId!=UserId && !IsManager(role)) return Forbid();
        if(request.Status!=PurchaseRequestStatus.Draft || !await db.PurchaseRequestLines.AnyAsync(x=>x.PurchaseRequestId==id))
            return await InvalidAsync("Only a non-empty draft can be submitted.");
        request.Status=PurchaseRequestStatus.Submitted; request.SubmittedAtUtc=DateTime.UtcNow; request.UpdatedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["ProcurementRequestNotice"]="Request submitted for independent approval.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostReviewAsync(int id,bool approve,string? comment)
    {
        var role=await RoleAsync(); if(role is null || !IsManager(role)) return Forbid();
        var request=await db.PurchaseRequests.SingleOrDefaultAsync(x=>x.Id==id);
        if(request is null) return NotFound();
        if(request.Status!=PurchaseRequestStatus.Submitted || request.RequesterUserId==UserId)
            return await InvalidAsync("Approval requires a submitted request and an independent reviewer.");
        request.Status=approve?PurchaseRequestStatus.Approved:PurchaseRequestStatus.Rejected;
        request.ReviewedByUserId=UserId; request.ReviewComment=Clean(comment,1000); request.UpdatedAtUtc=DateTime.UtcNow;
        if(approve) request.ApprovedAtUtc=DateTime.UtcNow; else request.RejectedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["ProcurementRequestNotice"]=approve?"Purchase request approved.":"Purchase request rejected.";
        return RedirectToPage();
    }
    private async Task<IActionResult> InvalidAsync(string message) { ModelState.AddModelError(string.Empty,message); await LoadPageAsync(); return Page(); }
    private static string? Clean(string? value,int max){var s=value?.Trim();return string.IsNullOrEmpty(s)?null:s[..Math.Min(s.Length,max)];}
}