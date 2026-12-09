using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Warehouse;

[Authorize]
public sealed class LotsModel(PortalDbContext db) : PageModel
{
    public sealed record LotRow(long Id, string LotCode, string Sku, string ItemName,
        string? SupplierName, string? SupplierLotCode, string? ReceivingDocumentNumber,
        decimal OnHand, string Unit, InventoryLotQualityStatus QualityStatus,
        DateTime ReceivedAtUtc, DateTime? ExpiryDate);

    public IReadOnlyList<InventoryItem> Items { get; private set; } = [];
    public IReadOnlyList<WarehouseLocation> Locations { get; private set; } = [];
    public IReadOnlyList<LotRow> Lots { get; private set; } = [];
    public bool CanReceive { get; private set; }
    public bool CanReviewQuality { get; private set; }
    public string? Notice { get; private set; }
    [BindProperty] public int ItemId { get; set; }
    [BindProperty] public int LocationId { get; set; }
    [BindProperty] public decimal Quantity { get; set; }
    [BindProperty] public string? SupplierName { get; set; }
    [BindProperty] public string? SupplierLotCode { get; set; }
    [BindProperty] public string? ReceivingDocumentNumber { get; set; }
    [BindProperty] public DateTime ReceivedAt { get; set; } = DateTime.Today;
    [BindProperty] public DateTime? ExpiryDate { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<string?> ActiveRoleAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is not > 0) return null;
        return await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private void SetPermissions(string? role)
    {
        CanReceive = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager" or "WarehouseStaff";
        CanReviewQuality = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager" or "QualityManager";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();
        SetPermissions(role);
        Notice = TempData["Notice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostReceiveAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();
        SetPermissions(role);
        if (!CanReceive) return Forbid();

        SupplierName = string.IsNullOrWhiteSpace(SupplierName) ? null : SupplierName.Trim();
        SupplierLotCode = string.IsNullOrWhiteSpace(SupplierLotCode) ? null : SupplierLotCode.Trim();
        ReceivingDocumentNumber = string.IsNullOrWhiteSpace(ReceivingDocumentNumber) ? null : ReceivingDocumentNumber.Trim();

        if (Quantity <= 0m || Quantity > 999999999999m || Quantity != decimal.Round(Quantity, 6) ||
            SupplierName is { Length: > 160 } || SupplierLotCode is { Length: > 80 } ||
            ReceivingDocumentNumber is { Length: > 80 } || ReceivedAt == default ||
            (ExpiryDate.HasValue && ExpiryDate.Value.Date < ReceivedAt.Date))
        {
            ModelState.AddModelError(string.Empty, "مقدار، تاریخ یا مشخصات محموله معتبر نیست. دقت مقدار حداکثر شش رقم اعشار است.");
            await LoadAsync();
            return Page();
        }

        var item = await db.InventoryItems.SingleOrDefaultAsync(x => x.Id == ItemId && x.IsActive);
        var location = await db.WarehouseLocations.SingleOrDefaultAsync(x => x.Id == LocationId && x.IsActive);
        if (item is null || location is null)
        {
            ModelState.AddModelError(string.Empty, "کالا یا محل انبار انتخاب‌شده معتبر نیست.");
            await LoadAsync();
            return Page();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var now = DateTime.UtcNow;
        var lotCode = $"LOT-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..25].ToUpperInvariant();
        var lot = new InventoryLot
        {
            InventoryItemId = item.Id,
            LotCode = lotCode,
            SupplierName = SupplierName,
            SupplierLotCode = SupplierLotCode,
            ReceivingDocumentNumber = ReceivingDocumentNumber,
            ReceivedAtUtc = DateTime.SpecifyKind(ReceivedAt.Date, DateTimeKind.Utc),
            ExpiryDate = ExpiryDate?.Date,
            QualityStatus = InventoryLotQualityStatus.Quarantined,
            CreatedByUserId = UserId,
            CreatedAtUtc = now
        };
        db.InventoryLots.Add(lot);
        await db.SaveChangesAsync();

        db.InventoryMovements.Add(new InventoryMovement
        {
            InventoryItemId = item.Id,
            WarehouseLocationId = location.Id,
            InventoryLotId = lot.Id,
            Type = InventoryMovementType.Receipt,
            Quantity = Quantity,
            ReferenceNumber = ReceivingDocumentNumber ?? $"RCV-{lotCode}",
            Notes = "رسید محموله؛ تا تأیید کنترل کیفیت در قرنطینه است.",
            CreatedByUserId = UserId,
            OccurredAtUtc = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "inventory.lot.received",
            Description = "محموله مواد اولیه با شناسه بچ ثبت شد.",
            EntityType = nameof(InventoryLot),
            EntityId = lotCode,
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = $"محموله با شناسه {lotCode} ثبت و تا تأیید کیفیت قرنطینه شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReviewQualityAsync(long lotId, InventoryLotQualityStatus status)
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();
        SetPermissions(role);
        if (!CanReviewQuality || status is not (InventoryLotQualityStatus.Released or InventoryLotQualityStatus.Rejected))
            return Forbid();

        var lot = await db.InventoryLots.SingleOrDefaultAsync(x => x.Id == lotId);
        if (lot is null) return NotFound();
        if (lot.QualityStatus != InventoryLotQualityStatus.Quarantined)
        {
            ModelState.AddModelError(string.Empty, "وضعیت این بچ قبلاً تعیین شده و قابل تغییر مستقیم نیست.");
            await LoadAsync();
            return Page();
        }

        lot.QualityStatus = status;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = status == InventoryLotQualityStatus.Released ? "inventory.lot.quality.released" : "inventory.lot.quality.rejected",
            Description = status == InventoryLotQualityStatus.Released ? "بچ پس از کنترل کیفیت آزاد شد." : "بچ پس از کنترل کیفیت رد شد.",
            EntityType = nameof(InventoryLot),
            EntityId = lot.LotCode,
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        TempData["Notice"] = status == InventoryLotQualityStatus.Released ? "بچ برای مصرف آزاد شد." : "بچ رد شد و برای مصرف قابل انتخاب نیست.";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Items = await db.InventoryItems.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        Locations = await db.WarehouseLocations.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        var lots = await db.InventoryLots.AsNoTracking().OrderByDescending(x => x.ReceivedAtUtc).Take(500).ToListAsync();
        var balances = await db.InventoryMovements.AsNoTracking().Where(x => x.InventoryLotId != null)
            .GroupBy(x => x.InventoryLotId)
            .Select(g => new
            {
                LotId = g.Key!.Value,
                Inbound = g.Where(x => x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease).Sum(x => (decimal?)x.Quantity) ?? 0m,
                Outbound = g.Where(x => x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease).Sum(x => (decimal?)x.Quantity) ?? 0m
            }).ToListAsync();
        var itemById = Items.ToDictionary(x => x.Id);
        var balanceByLot = balances.ToDictionary(x => x.LotId, x => x.Inbound - x.Outbound);
        Lots = lots.Where(x => itemById.ContainsKey(x.InventoryItemId)).Select(x =>
        {
            var item = itemById[x.InventoryItemId];
            return new LotRow(x.Id, x.LotCode, item.Sku, item.Name, x.SupplierName, x.SupplierLotCode,
                x.ReceivingDocumentNumber, balanceByLot.GetValueOrDefault(x.Id), item.Unit,
                x.QualityStatus, x.ReceivedAtUtc, x.ExpiryDate);
        }).ToList();
    }
}