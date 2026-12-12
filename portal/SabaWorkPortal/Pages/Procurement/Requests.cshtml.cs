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
    public sealed record ItemOption(int Id, string Sku, string Name, string Unit);
    public sealed record RequestRow(int Id, string Number, string Purpose, string Requester, DateTime RequiredBy, PurchaseRequestStatus Status, int Lines);
    public sealed class RequestLineInput
    {
        public int? InventoryItemId { get; set; }
        public string ItemDescription { get; set; } = "";
        public string Unit { get; set; } = "";
        public decimal RequestedQuantity { get; set; }
        public decimal? EstimatedUnitPrice { get; set; }
        public string CurrencyCode { get; set; } = "IRR";
        public string? TechnicalSpecification { get; set; }
        public string? SpecificationRevision { get; set; }
    }

    public IReadOnlyList<ItemOption> Items { get; private set; } = [];
    public IReadOnlyList<RequestRow> Requests { get; private set; } = [];
    public string? Notice { get; private set; }
    public bool CanReview { get; private set; }
    [BindProperty] public int? RequestId { get; set; }
    [BindProperty] public string Purpose { get; set; } = "";
    [BindProperty] public string? Justification { get; set; }
    [BindProperty] public string? CostCenterCode { get; set; }
    [BindProperty] public DateTime RequiredByDate { get; set; } = DateTime.Today.AddDays(7);
    [BindProperty] public List<RequestLineInput> Lines { get; set; } = [new()];
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;

    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();

    private bool IsManager(string? role) => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProcurementManager" or "FinanceManager" or "WarehouseManager" or "ProductionManager";

    private async Task<IActionResult> LoadPageAsync()
    {
        CanReview = IsManager(await RoleAsync());
        Items = await db.InventoryItems.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Sku)
            .Select(x => new ItemOption(x.Id, x.Sku, x.Name, x.Unit)).ToListAsync();
        Requests = await db.PurchaseRequests.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new RequestRow(x.Id, x.RequestNumber, x.Purpose, x.RequesterUserId, x.RequiredByDate, x.Status, x.Lines.Count)).Take(200).ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || (role is not null && (IsManager(role) || role is "ProductionManager" or "WarehouseManager" or "WarehouseStaff")))) return Forbid();
        Notice = TempData["ProcurementRequestNotice"] as string;
        if (id.HasValue)
        {
            var draft = await db.PurchaseRequests.Include(x => x.Lines)
                .SingleOrDefaultAsync(x => x.Id == id.Value && x.CompanyId == CompanyId && x.Status == PurchaseRequestStatus.Draft);
            if (draft is null) return NotFound();
            if (draft.RequesterUserId != UserId && draft.OwnerUserId != UserId && !IsManager(role)) return Forbid();
            RequestId = draft.Id;
            Purpose = draft.Purpose;
            Justification = draft.Justification;
            CostCenterCode = draft.CostCenterCode;
            RequiredByDate = draft.RequiredByDate;
            Lines = draft.Lines.OrderBy(x => x.LineNumber).Select(x => new RequestLineInput {
                InventoryItemId = x.InventoryItemId, ItemDescription = x.ItemDescription, Unit = x.Unit,
                RequestedQuantity = x.RequestedQuantity, EstimatedUnitPrice = x.EstimatedUnitPrice,
                CurrencyCode = x.CurrencyCode, TechnicalSpecification = x.TechnicalSpecification,
                SpecificationRevision = x.SpecificationRevision
            }).ToList();
            if (Lines.Count == 0) Lines.Add(new());
        }
        return await LoadPageAsync();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || (role is not null && (IsManager(role) || role is "ProductionManager" or "WarehouseManager" or "WarehouseStaff")))) return Forbid();
        Purpose = (Purpose ?? "").Trim();
        if (CompanyId <= 0 || Purpose.Length is < 3 or > 300 || RequiredByDate.Date < DateTime.Today ||
            Lines is null || Lines.Count is < 1 or > 100)
            return await InvalidAsync("Enter a valid purpose and required date, and provide between 1 and 100 request lines.");

        var normalized = new List<RequestLineInput>(Lines.Count);
        foreach (var line in Lines)
        {
            line.ItemDescription = (line.ItemDescription ?? "").Trim();
            line.Unit = (line.Unit ?? "").Trim().ToUpperInvariant();
            line.CurrencyCode = (line.CurrencyCode ?? "IRR").Trim().ToUpperInvariant();
            if ((line.InventoryItemId is null && (line.ItemDescription.Length is < 2 or > 240 || line.Unit.Length is < 1 or > 30)) ||
                line.ItemDescription.Length > 240 || line.Unit.Length > 30 || line.RequestedQuantity <= 0 || line.RequestedQuantity > 1000000000m || line.RequestedQuantity != decimal.Round(line.RequestedQuantity, 6) ||
                (line.EstimatedUnitPrice.HasValue && (line.EstimatedUnitPrice.Value < 0 || line.EstimatedUnitPrice.Value > 1000000000000m || line.EstimatedUnitPrice.Value != decimal.Round(line.EstimatedUnitPrice.Value, 6))) ||
                line.CurrencyCode.Length != 3 || !line.CurrencyCode.All(char.IsAsciiLetter))
                return await InvalidAsync("Check every line's item description, unit, quantity, price and currency.");

            if (line.InventoryItemId.HasValue)
            {
                var item = await db.InventoryItems.SingleOrDefaultAsync(x => x.Id == line.InventoryItemId.Value && x.CompanyId == CompanyId && x.IsActive);
                if (item is null) return await InvalidAsync("One selected inventory item is unavailable in the active company.");
                if (string.IsNullOrWhiteSpace(line.Unit)) line.Unit = item.Unit.Trim().ToUpperInvariant();
                if (!string.Equals(item.Unit, line.Unit, StringComparison.OrdinalIgnoreCase))
                    return await InvalidAsync("The unit of a selected inventory item does not match its inventory unit.");
                if (string.IsNullOrWhiteSpace(line.ItemDescription)) line.ItemDescription = item.Name;
            }
            line.TechnicalSpecification = Clean(line.TechnicalSpecification, 1000);
            line.SpecificationRevision = Clean(line.SpecificationRevision, 80);
            normalized.Add(line);
        }

        if (RequestId.HasValue)
        {
            var draft = await db.PurchaseRequests.Include(x => x.Lines)
                .SingleOrDefaultAsync(x => x.Id == RequestId.Value && x.CompanyId == CompanyId && x.Status == PurchaseRequestStatus.Draft);
            if (draft is null) return NotFound();
            if (draft.RequesterUserId != UserId && draft.OwnerUserId != UserId && !IsManager(role)) return Forbid();
            draft.Purpose = Purpose;
            draft.Justification = Clean(Justification, 2000);
            draft.CostCenterCode = Clean(CostCenterCode, 40);
            draft.RequiredByDate = DateTime.SpecifyKind(RequiredByDate.Date, DateTimeKind.Utc);
            var oldLines = draft.Lines.OrderBy(x => x.LineNumber).ToList();
            for (var i = 0; i < normalized.Count; i++)
            {
                var input = normalized[i];
                var entity = i < oldLines.Count ? oldLines[i] : new PurchaseRequestLine { CompanyId = CompanyId, PurchaseRequestId = draft.Id };
                ApplyLine(entity, input, i + 1);
                if (i >= oldLines.Count) db.PurchaseRequestLines.Add(entity);
            }
            foreach (var removed in oldLines.Skip(normalized.Count)) db.PurchaseRequestLines.Remove(removed);
            draft.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            TempData["ProcurementRequestNotice"] = $"Draft {draft.RequestNumber} updated with {normalized.Count} line(s).";
            return RedirectToPage();
        }

        var now = DateTime.UtcNow;
        var request = new PurchaseRequest {
            RequestNumber = $"PR-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..27],
            RequesterUserId = UserId, OwnerUserId = UserId, Purpose = Purpose,
            Justification = Clean(Justification, 2000), CostCenterCode = Clean(CostCenterCode, 40),
            RequiredByDate = DateTime.SpecifyKind(RequiredByDate.Date, DateTimeKind.Utc),
            Status = PurchaseRequestStatus.Draft, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.PurchaseRequests.Add(request);
        await db.SaveChangesAsync();
        for (var i = 0; i < normalized.Count; i++)
        {
            var entity = new PurchaseRequestLine { CompanyId = CompanyId, PurchaseRequestId = request.Id };
            ApplyLine(entity, normalized[i], i + 1);
            db.PurchaseRequestLines.Add(entity);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["ProcurementRequestNotice"] = $"Draft {request.RequestNumber} created with {normalized.Count} line(s). Submit it for approval when ready.";
        return RedirectToPage();
    }

    private static void ApplyLine(PurchaseRequestLine entity, RequestLineInput input, int number)
    {
        entity.LineNumber = number;
        entity.InventoryItemId = input.InventoryItemId;
        entity.ItemDescription = input.ItemDescription;
        entity.Unit = input.Unit;
        entity.RequestedQuantity = input.RequestedQuantity;
        entity.EstimatedUnitPrice = input.EstimatedUnitPrice;
        entity.CurrencyCode = input.CurrencyCode;
        entity.TechnicalSpecification = input.TechnicalSpecification;
        entity.SpecificationRevision = input.SpecificationRevision;
    }

    public async Task<IActionResult> OnPostSubmitAsync(int id)
    {
        var role = await RoleAsync();
        if (role is null && !User.IsInRole("SuperAdmin")) return Forbid();
        var request = await db.PurchaseRequests.SingleOrDefaultAsync(x => x.Id == id && x.CompanyId == CompanyId);
        if (request is null) return NotFound();
        if (request.RequesterUserId != UserId && request.OwnerUserId != UserId && !IsManager(role)) return Forbid();
        if (request.Status != PurchaseRequestStatus.Draft || !await db.PurchaseRequestLines.AnyAsync(x => x.CompanyId == CompanyId && x.PurchaseRequestId == id))
            return await InvalidAsync("Only a non-empty draft can be submitted.");
        request.Status = PurchaseRequestStatus.Submitted;
        request.SubmittedAtUtc = DateTime.UtcNow;
        request.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["ProcurementRequestNotice"] = "Request submitted for independent approval.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReviewAsync(int id, bool approve, string? comment)
    {
        var role = await RoleAsync();
        if (!User.IsInRole("SuperAdmin") && (role is null || !IsManager(role))) return Forbid();
        var request = await db.PurchaseRequests.SingleOrDefaultAsync(x => x.Id == id && x.CompanyId == CompanyId);
        if (request is null) return NotFound();
        if (!approve && string.IsNullOrWhiteSpace(comment)) return await InvalidAsync("A rejection reason is required.");
        if (request.Status != PurchaseRequestStatus.Submitted || request.RequesterUserId == UserId)
            return await InvalidAsync("Approval requires a submitted request and an independent reviewer.");
        request.Status = approve ? PurchaseRequestStatus.Approved : PurchaseRequestStatus.Rejected;
        request.ReviewedByUserId = UserId;
        request.ReviewComment = Clean(comment, 1000);
        request.UpdatedAtUtc = DateTime.UtcNow;
        if (approve) request.ApprovedAtUtc = DateTime.UtcNow; else request.RejectedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["ProcurementRequestNotice"] = approve ? "Purchase request approved." : "Purchase request rejected.";
        return RedirectToPage();
    }

    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        if (Lines is null || Lines.Count == 0) Lines = [new()];
        await LoadPageAsync();
        return Page();
    }

    private static string? Clean(string? value, int max)
    {
        var s = value?.Trim();
        return string.IsNullOrEmpty(s) ? null : s[..Math.Min(s.Length, max)];
    }
}