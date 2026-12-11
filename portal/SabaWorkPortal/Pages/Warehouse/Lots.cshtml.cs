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
    public sealed record LotLocationOption(long LotId, int LocationId, string Label, decimal OnHand);

    public IReadOnlyList<InventoryItem> Items { get; private set; } = [];
    public IReadOnlyList<WarehouseLocation> Locations { get; private set; } = [];
    public IReadOnlyList<LotRow> Lots { get; private set; } = [];
    public IReadOnlyList<LotLocationOption> LotLocationOptions { get; private set; } = [];
    public bool CanReceive { get; private set; }
    public bool CanReviewQuality { get; private set; }
    public string? Notice { get; private set; }
    [BindProperty] public int ItemId { get; set; }
    [BindProperty] public int LocationId { get; set; }
    [BindProperty] public decimal Quantity { get; set; }
    [BindProperty] public decimal UnitCost { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "IRR";
    [BindProperty] public string? SupplierName { get; set; }
    [BindProperty] public string? SupplierLotCode { get; set; }
    [BindProperty] public string? ReceivingDocumentNumber { get; set; }
    [BindProperty] public DateTime ReceivedAt { get; set; } = DateTime.Today;
    [BindProperty] public DateTime? ExpiryDate { get; set; }
    [BindProperty] public string IssueLotLocationKey { get; set; } = "";
    [BindProperty] public decimal IssueQuantity { get; set; }
    [BindProperty] public string IssueReference { get; set; } = "";
    [BindProperty] public string? IssueNotes { get; set; }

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

        CurrencyCode = (CurrencyCode ?? "").Trim().ToUpperInvariant();
        SupplierName = string.IsNullOrWhiteSpace(SupplierName) ? null : SupplierName.Trim();
        SupplierLotCode = string.IsNullOrWhiteSpace(SupplierLotCode) ? null : SupplierLotCode.Trim();
        ReceivingDocumentNumber = string.IsNullOrWhiteSpace(ReceivingDocumentNumber) ? null : ReceivingDocumentNumber.Trim();

        if (Quantity <= 0m || Quantity > 999999999999m || Quantity != decimal.Round(Quantity, 6) || UnitCost <= 0m || UnitCost > 999999999999m || UnitCost != decimal.Round(UnitCost, 6) || CurrencyCode.Length != 3 || !CurrencyCode.All(char.IsAsciiLetter) ||
            SupplierName is { Length: > 160 } || SupplierLotCode is { Length: > 80 } ||
            ReceivingDocumentNumber is { Length: > 80 } || ReceivedAt == default ||
            (ExpiryDate.HasValue && ExpiryDate.Value.Date < ReceivedAt.Date))
        {
            ModelState.AddModelError(string.Empty, "مقدار، بهای واحد خرید، تاریخ یا مشخصات محموله معتبر نیست. بهای واحد باید مثبت و دقت مقدار حداکثر شش رقم اعشار باشد.");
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
            UnitCost = UnitCost,
            CurrencyCode = CurrencyCode,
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


    public async Task<IActionResult> OnPostIssueLotAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();
        SetPermissions(role);
        if (!CanReceive) return Forbid();

        var key = (IssueLotLocationKey ?? "").Split(':');
        if (key.Length != 2 || !long.TryParse(key[0], out var lotId) || !int.TryParse(key[1], out var locationId) ||
            IssueQuantity <= 0m || IssueQuantity > 999999999999m || IssueQuantity != decimal.Round(IssueQuantity, 6) ||
            string.IsNullOrWhiteSpace(IssueReference) || IssueReference.Trim().Length > 80 ||
            IssueNotes is { Length: > 1000 })
        {
            ModelState.AddModelError(string.Empty, "بچ، محل، مقدار یا شماره دستور تولید معتبر نیست؛ شماره دستور تولید الزامی است.");
            await LoadAsync();
            return Page();
        }

        var lot = await db.InventoryLots.SingleOrDefaultAsync(x => x.Id == lotId);
        var location = await db.WarehouseLocations.SingleOrDefaultAsync(x => x.Id == locationId && x.IsActive);
        if (lot is null || location is null || lot.QualityStatus != InventoryLotQualityStatus.Released)
        {
            ModelState.AddModelError(string.Empty, "فقط بچ آزادشده و محل معتبر امکان تحویل به تولید دارد.");
            await LoadAsync();
            return Page();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var inbound = await db.InventoryMovements.Where(x => x.InventoryLotId == lotId && x.WarehouseLocationId == locationId &&
            (x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease)).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var outbound = await db.InventoryMovements.Where(x => x.InventoryLotId == lotId && x.WarehouseLocationId == locationId &&
            (x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease)).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var reserved = await db.ProductionMaterialReservations.Where(x => x.InventoryLotId == lotId && x.WarehouseLocationId == locationId && x.Status == ProductionMaterialReservationStatus.Active).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var available = inbound - outbound - reserved;
        if (available < IssueQuantity)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, $"موجودی این بچ در محل انتخاب‌شده کافی نیست. مانده: {available:N6}");
            await LoadAsync();
            return Page();
        }

        var now = DateTime.UtcNow;
        var reference = IssueReference.Trim();
        db.InventoryMovements.Add(new InventoryMovement
        {
            InventoryItemId = lot.InventoryItemId,
            WarehouseLocationId = locationId,
            InventoryLotId = lot.Id,
            Type = InventoryMovementType.Issue,
            Quantity = IssueQuantity,
            ReferenceNumber = reference,
            Notes = string.IsNullOrWhiteSpace(IssueNotes) ? "تحویل بچ تأییدشده به تولید" : IssueNotes.Trim(),
            CreatedByUserId = UserId,
            OccurredAtUtc = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "inventory.lot.issued.to-production",
            Description = "مصرف بچ مواد اولیه برای دستور تولید ثبت شد.",
            EntityType = nameof(InventoryLot),
            EntityId = lot.LotCode,
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Notice"] = $"مقدار {IssueQuantity:N6} از بچ {lot.LotCode} برای دستور {reference} تحویل تولید شد.";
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
        var lotLocationBalances = await db.InventoryMovements.AsNoTracking().Where(x => x.InventoryLotId != null)
            .GroupBy(x => new { LotId = x.InventoryLotId!.Value, x.WarehouseLocationId })
            .Select(g => new
            {
                g.Key.LotId,
                g.Key.WarehouseLocationId,
                Inbound = g.Where(x => x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease).Sum(x => (decimal?)x.Quantity) ?? 0m,
                Outbound = g.Where(x => x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease).Sum(x => (decimal?)x.Quantity) ?? 0m
            }).ToListAsync();
        var lotById = lots.ToDictionary(x => x.Id);
        var locationById = Locations.ToDictionary(x => x.Id);
        LotLocationOptions = lotLocationBalances.Where(x => lotById.ContainsKey(x.LotId) && locationById.ContainsKey(x.WarehouseLocationId))
            .Select(x =>
            {
                var lot = lotById[x.LotId];
                var item = itemById.GetValueOrDefault(lot.InventoryItemId);
                var location = locationById[x.WarehouseLocationId];
                var onHand = x.Inbound - x.Outbound;
                return (lot, item, location, onHand);
            })
            .Where(x => x.item is not null && x.lot.QualityStatus == InventoryLotQualityStatus.Released && x.onHand > 0m)
            .Select(x => new LotLocationOption(x.lot.Id, x.location.Id,
                $"{x.lot.LotCode} — {x.item!.Name} — {x.location.Name} ({x.onHand:N6} {x.item.Unit})", x.onHand))
            .OrderBy(x => x.Label).ToList();

        Lots = lots.Where(x => itemById.ContainsKey(x.InventoryItemId)).Select(x =>
        {
            var item = itemById[x.InventoryItemId];
            return new LotRow(x.Id, x.LotCode, item.Sku, item.Name, x.SupplierName, x.SupplierLotCode,
                x.ReceivingDocumentNumber, balanceByLot.GetValueOrDefault(x.Id), item.Unit,
                x.QualityStatus, x.ReceivedAtUtc, x.ExpiryDate);
        }).ToList();
    }
}