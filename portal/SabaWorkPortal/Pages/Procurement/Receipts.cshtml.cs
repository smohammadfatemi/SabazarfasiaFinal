using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Procurement;

[Authorize]
public sealed class ReceiptsModel(PortalDbContext db) : PageModel
{
    public sealed record OpenLine(int OrderId, int LineId, string OrderNumber, string Supplier, string Item, string Unit,
        decimal Ordered, decimal Received, decimal Outstanding, decimal UnitCost, string Currency, bool IsStockItem);
    public sealed record ReceiptRow(string Number, string OrderNumber, string Supplier, DateTime ReceivedAt,
        string DeliveryNote, int Lines, decimal Quantity, string Status);
    public IReadOnlyList<OpenLine> OpenLines { get; private set; } = [];
    public IReadOnlyList<WarehouseLocation> Locations { get; private set; } = [];
    public IReadOnlyList<ReceiptRow> Receipts { get; private set; } = [];
    public string? Notice { get; private set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;
    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();
    private bool CanReceive(string? role) => User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager" or "WarehouseStaff";

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await RoleAsync();
        if (!CanReceive(role)) return Forbid();
        Notice = TempData["GoodsReceiptNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostReceiveAsync(int orderId, int lineId, int locationId, decimal quantity,
        string? supplierDeliveryNote, string? supplierLotCode, DateTime? expiryDate)
    {
        var role = await RoleAsync();
        if (!CanReceive(role)) return Forbid();
        if (quantity <= 0m || quantity > 1000000000m || quantity != decimal.Round(quantity, 6) ||
            (supplierDeliveryNote?.Trim().Length ?? 0) > 80 || (supplierLotCode?.Trim().Length ?? 0) > 80 ||
            (expiryDate.HasValue && expiryDate.Value.Date < DateTime.UtcNow.Date))
            return await InvalidAsync("Check received quantity, delivery document, supplier lot and expiry date.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.PurchaseOrders.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == orderId);
        if (order is null) return NotFound();
        if (order.Status is not (PurchaseOrderStatus.Issued or PurchaseOrderStatus.PartiallyReceived))
            return await InvalidAsync("Only issued or partially received purchase orders can receive goods.");
        var line = order.Lines.SingleOrDefault(x => x.Id == lineId);
        if (line is null) return NotFound();
        if (!line.InventoryItemId.HasValue)
            return await InvalidAsync("This order line is a non-stock service and cannot create an inventory receipt.");
        var outstanding = line.OrderedQuantity - line.ReceivedQuantity;
        if (outstanding <= 0m || quantity > outstanding)
            return await InvalidAsync("Received quantity exceeds the remaining open quantity on this order line.");
        var item = await db.InventoryItems.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == line.InventoryItemId.Value && x.IsActive);
        var location = await db.WarehouseLocations.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == locationId && x.IsActive);
        if (item is null || location is null) return await InvalidAsync("Select an active inventory item and warehouse location in this company.");
        var supplier = await db.ProcurementSuppliers.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.SupplierId);
        if (supplier is null) return await InvalidAsync("The purchase order supplier could not be verified.");

        var now = DateTime.UtcNow;
        var unitCost = line.UnitPrice - (line.DiscountAmount / line.OrderedQuantity) + (line.TaxAmount / line.OrderedQuantity);
        unitCost = decimal.Round(unitCost, 6, MidpointRounding.AwayFromZero);
        if (unitCost < 0m) return await InvalidAsync("The net inventory unit cost cannot be negative.");
        var receiptNumber = $"GR-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..27];
        var lotCode = $"LOT-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..25].ToUpperInvariant();
        var deliveryNote = Clean(supplierDeliveryNote, 80);
        var receipt = new ProcurementGoodsReceipt {
            ReceiptNumber = receiptNumber, PurchaseOrderId = order.Id, SupplierDeliveryNote = deliveryNote,
            ReceivedAtUtc = now, ReceivedByUserId = UserId, Status = ProcurementGoodsReceiptStatus.QualityPending
        };
        db.ProcurementGoodsReceipts.Add(receipt);
        await db.SaveChangesAsync();

        var lot = new InventoryLot {
            InventoryItemId = item.Id, LotCode = lotCode, SupplierName = supplier.LegalName,
            SupplierLotCode = Clean(supplierLotCode, 80), ReceivingDocumentNumber = receiptNumber,
            ReceivedAtUtc = now, ExpiryDate = expiryDate?.Date,
            QualityStatus = InventoryLotQualityStatus.Quarantined, UnitCost = unitCost,
            CurrencyCode = line.CurrencyCode, CreatedByUserId = UserId, CreatedAtUtc = now
        };
        db.InventoryLots.Add(lot);
        await db.SaveChangesAsync();

        var movement = new InventoryMovement {
            InventoryItemId = item.Id, WarehouseLocationId = location.Id, InventoryLotId = lot.Id,
            Type = InventoryMovementType.Receipt, Quantity = quantity, ReferenceNumber = receiptNumber,
            Notes = $"PO {order.OrderNumber}; line {line.Id}; awaiting quality release.",
            CreatedByUserId = UserId, OccurredAtUtc = now
        };
        db.InventoryMovements.Add(movement);
        await db.SaveChangesAsync();

        receipt.Lines.Add(new ProcurementGoodsReceiptLine {
            CompanyId = CompanyId, PurchaseOrderLineId = line.Id, InventoryItemId = item.Id,
            InventoryLotId = lot.Id, InventoryMovementId = movement.Id, Quantity = quantity,
            UnitCost = unitCost, CurrencyCode = line.CurrencyCode
        });
        line.ReceivedQuantity += quantity;
        order.Status = order.Lines.All(x => x.ReceivedQuantity >= x.OrderedQuantity)
            ? PurchaseOrderStatus.Received : PurchaseOrderStatus.PartiallyReceived;
        db.ActivityLogs.Add(new PortalActivityLog {
            UserId = UserId, ActionKey = "procurement.goods-receipt.created",
            Description = $"Goods receipt {receiptNumber} recorded for purchase order {order.OrderNumber}; lot {lotCode} is quarantined pending quality release.",
            EntityType = nameof(ProcurementGoodsReceipt), EntityId = receiptNumber, OccurredAt = now
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["GoodsReceiptNotice"] = $"Receipt {receiptNumber} recorded. Lot {lotCode} is quarantined until Quality approval.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostConfirmServiceAsync(int orderId, int lineId, string? acceptanceEvidence)
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProcurementManager" or "FinanceManager" or "ProductionManager"))
            return Forbid();
        acceptanceEvidence = Clean(acceptanceEvidence, 2000);
        if (string.IsNullOrWhiteSpace(acceptanceEvidence) || acceptanceEvidence.Length < 10)
            return await InvalidAsync("Service acceptance requires documented evidence of at least 10 characters.");
        var order = await db.PurchaseOrders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == orderId);
        if (order is null) return NotFound();
        var line = order.Lines.SingleOrDefault(x => x.Id == lineId);
        if (line is null) return NotFound();
        if (order.Status is not (PurchaseOrderStatus.Issued or PurchaseOrderStatus.PartiallyReceived) ||
            line.InventoryItemId.HasValue || line.ReceivedQuantity >= line.OrderedQuantity ||
            await db.ProcurementServiceAcceptances.AnyAsync(x => x.CompanyId == CompanyId && x.PurchaseOrderLineId == lineId))
            return await InvalidAsync("Only an outstanding non-stock service line can be accepted once.");
        var quote = await db.ProcurementQuotations.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.QuotationId);
        var rfq = await db.ProcurementRfqs.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.RfqId);
        var request = await db.PurchaseRequests.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == order.PurchaseRequestId);
        if (quote is null || rfq is null || request is null || order.CreatedByUserId == UserId ||
            quote.RecordedByUserId == UserId || rfq.CreatedByUserId == UserId || rfq.EvaluatedByUserId == UserId ||
            request.RequesterUserId == UserId || request.OwnerUserId == UserId)
            return await InvalidAsync("Service acceptance requires an independent approver.");
        db.ProcurementServiceAcceptances.Add(new ProcurementServiceAcceptance {
            CompanyId = CompanyId, PurchaseOrderLineId = line.Id, AcceptedByUserId = UserId,
            AcceptedAtUtc = DateTime.UtcNow, AcceptanceEvidence = acceptanceEvidence
        });
        line.ReceivedQuantity = line.OrderedQuantity;
        order.Status = order.Lines.All(x => x.ReceivedQuantity >= x.OrderedQuantity)
            ? PurchaseOrderStatus.Received : PurchaseOrderStatus.PartiallyReceived;
        db.ActivityLogs.Add(new PortalActivityLog {
            UserId = UserId, ActionKey = "procurement.service.accepted",
            Description = $"Non-stock service line {line.Id} accepted against purchase order {order.OrderNumber}.",
            EntityType = nameof(PurchaseOrderLine), EntityId = line.Id.ToString(), OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        TempData["GoodsReceiptNotice"] = "Service acceptance recorded with evidence.";
        return RedirectToPage();
    }
    private async Task LoadAsync()
    {
        Locations = await db.WarehouseLocations.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.IsActive).OrderBy(x => x.Name).ToListAsync();
        var orders = await db.PurchaseOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.CompanyId == CompanyId && (x.Status == PurchaseOrderStatus.Issued || x.Status == PurchaseOrderStatus.PartiallyReceived))
            .OrderBy(x => x.CreatedAtUtc).ToListAsync();
        var supplierIds = orders.Select(x => x.SupplierId).Distinct().ToArray();
        var suppliers = await db.ProcurementSuppliers.AsNoTracking().Where(x => x.CompanyId == CompanyId && supplierIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.LegalName);
        var itemIds = orders.SelectMany(x => x.Lines).Where(x => x.InventoryItemId.HasValue).Select(x => x.InventoryItemId!.Value).Distinct().ToArray();
        var items = await db.InventoryItems.AsNoTracking().Where(x => x.CompanyId == CompanyId && itemIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name);
        OpenLines = orders.SelectMany(o => o.Lines.Where(l => l.ReceivedQuantity < l.OrderedQuantity)
            .Select(l => new OpenLine(o.Id, l.Id, o.OrderNumber, suppliers.GetValueOrDefault(o.SupplierId, ""),
                l.InventoryItemId.HasValue ? items.GetValueOrDefault(l.InventoryItemId.Value, l.ItemDescription) : l.ItemDescription,
                l.Unit, l.OrderedQuantity, l.ReceivedQuantity, l.OrderedQuantity - l.ReceivedQuantity,
                decimal.Round(l.UnitPrice - l.DiscountAmount / l.OrderedQuantity + l.TaxAmount / l.OrderedQuantity, 6),
                l.CurrencyCode, l.InventoryItemId.HasValue))).ToList();
        var rows = await (from r in db.ProcurementGoodsReceipts.AsNoTracking()
            join o in db.PurchaseOrders.AsNoTracking() on new { r.CompanyId, Id = r.PurchaseOrderId } equals new { o.CompanyId, o.Id }
            join s in db.ProcurementSuppliers.AsNoTracking() on new { o.CompanyId, Id = o.SupplierId } equals new { s.CompanyId, s.Id }
            select new { r.ReceiptNumber, o.OrderNumber, Supplier = s.LegalName, r.ReceivedAtUtc, r.SupplierDeliveryNote, r.Lines, r.Status })
            .OrderByDescending(x => x.ReceivedAtUtc).Take(200).ToListAsync();
        Receipts = rows.Select(x => new ReceiptRow(x.ReceiptNumber, x.OrderNumber, x.Supplier, x.ReceivedAtUtc,
            x.SupplierDeliveryNote ?? "", x.Lines.Count, x.Lines.Sum(l => l.Quantity), x.Status.ToString())).ToList();
    }

    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        await LoadAsync();
        return Page();
    }
    private static string? Clean(string? value, int max) { var s = value?.Trim(); return string.IsNullOrEmpty(s) ? null : s[..Math.Min(s.Length, max)]; }
}