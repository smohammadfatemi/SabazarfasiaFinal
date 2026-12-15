using System.Data;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Sales;

[Authorize]
public sealed class OrderDetailsModel(PortalDbContext db) : PageModel
{
    public sealed record LotLocationOption(long LotId, int LocationId, int InventoryItemId, string Key, string Label, decimal AvailableQuantity);
    public sealed record ReservationRow(long Id, long SalesOrderLineId, string Sku, string LotCode, string LocationName,
        decimal Quantity, SalesOrderReservationStatus Status, string ReservedAt);
    public sealed record LineRow(SalesOrderLine Line, decimal ReservedQuantity)
    {
        public decimal RemainingToReserve => Math.Max(0m, Line.QuantityOrdered - ReservedQuantity);
    }

    public SalesOrder? Order { get; private set; }
    public IReadOnlyList<LineRow> Lines { get; private set; } = [];
    public IReadOnlyList<ReservationRow> Reservations { get; private set; } = [];
    public IReadOnlyList<LotLocationOption> LotOptions { get; private set; } = [];
    public bool CanManage { get; private set; }
    public bool CanReserve { get; private set; }
    public bool CanConfirm { get; private set; }
    public string? Notice { get; private set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private bool IsSuperAdmin => User.IsInRole("SuperAdmin");

    private async Task<string?> RoleAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is not > 0) return null;
        return await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private bool CanManageRole(string? role) => IsSuperAdmin || role is "CompanyAdmin" or "SalesManager" or "CRMManager";
    private bool CanReserveRole(string? role) => CanManageRole(role) || role is "WarehouseManager" or "WarehouseStaff";

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var role = await RoleAsync();
        if (!CanReserveRole(role)) return Forbid();
        if (db.CurrentCompanyId is not > 0) return Forbid();
        if (!await LoadAsync(id, role)) return NotFound();
        Notice = TempData["SalesNotice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostReserveLotAsync(long orderId, long lineId, string? lotLocationKey,
        decimal quantity, CancellationToken ct)
    {
        var role = await RoleAsync();
        if (!CanReserveRole(role)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        if (quantity <= 0m || quantity > 999999999999m)
            return await InvalidAsync(orderId, "مقدار رزرو باید مثبت و معتبر باشد.", role, ct);

        var parts = (lotLocationKey ?? "").Split(':', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var lotId)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var locationId))
            return await InvalidAsync(orderId, "بچ و محل انبار انتخاب‌شده معتبر نیست.", role, ct);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.SalesOrders.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == orderId, ct);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Draft)
            return await InvalidAsync(orderId, "رزرو فقط برای سفارش پیش‌نویس مجاز است.", role, ct);

        var line = await db.SalesOrderLines.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.SalesOrderId == order.Id && x.Id == lineId, ct);
        var lot = await db.InventoryLots.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == lotId && x.QualityStatus == InventoryLotQualityStatus.Released
            && (x.ExpiryDate == null || x.ExpiryDate >= DateTime.UtcNow.Date), ct);
        var location = await db.WarehouseLocations.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == locationId && x.IsActive, ct);
        if (line is null || lot is null || location is null || lot.InventoryItemId != line.InventoryItemId || lot.UnitCost <= 0m)
            return await InvalidAsync(orderId, "ردیف سفارش، بچ آزادشده یا محل انبار معتبر نیست؛ بچ باید بهای مثبت و ثبت‌شده داشته باشد.", role, ct);

        var alreadyReservedForLine = await db.SalesOrderReservations
            .Where(x => x.CompanyId == companyId && x.SalesOrderLineId == line.Id && x.Status == SalesOrderReservationStatus.Active)
            .SumAsync(x => (decimal?)x.Quantity, ct) ?? 0m;
        if (alreadyReservedForLine + quantity > line.QuantityOrdered)
            return await InvalidAsync(orderId, $"مقدار رزرو از باقیمانده ردیف سفارش بیشتر است. باقیمانده: {Math.Max(0m, line.QuantityOrdered - alreadyReservedForLine):N3}.", role, ct);

        var itemLots = await db.InventoryLots.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.InventoryItemId == line.InventoryItemId
                && x.QualityStatus == InventoryLotQualityStatus.Released
                && (x.ExpiryDate == null || x.ExpiryDate >= DateTime.UtcNow.Date))
            .ToListAsync(ct);
        var itemLotIds = itemLots.Select(x => x.Id).ToArray();
        var movements = await db.InventoryMovements.AsNoTracking()
            .Where(x => x.CompanyId == companyId && itemLotIds.Contains(x.InventoryLotId ?? 0)
                && x.WarehouseLocationId == locationId).ToListAsync(ct);
        var productionReservations = await db.ProductionMaterialReservations.AsNoTracking()
            .Where(x => x.CompanyId == companyId && itemLotIds.Contains(x.InventoryLotId)
                && x.WarehouseLocationId == locationId && x.Status == ProductionMaterialReservationStatus.Active)
            .ToListAsync(ct);
        var salesReservations = await db.SalesOrderReservations.AsNoTracking()
            .Where(x => x.CompanyId == companyId && itemLotIds.Contains(x.InventoryLotId)
                && x.WarehouseLocationId == locationId && x.Status == SalesOrderReservationStatus.Active)
            .ToListAsync(ct);

        decimal Balance(long selectedLotId) => movements.Where(x => x.InventoryLotId == selectedLotId)
            .Sum(x => x.Type is InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease ? x.Quantity : -x.Quantity);
        decimal Available(long selectedLotId) => Balance(selectedLotId)
            - productionReservations.Where(x => x.InventoryLotId == selectedLotId).Sum(x => x.Quantity)
            - salesReservations.Where(x => x.InventoryLotId == selectedLotId).Sum(x => x.Quantity);

        var available = Available(lot.Id);
        if (quantity > available)
            return await InvalidAsync(orderId, $"موجودی آزاد بچ کافی نیست. موجودی آزاد: {Math.Max(0m, available):N3}.", role, ct);

        var policy = await db.CompanyCostingPolicies.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.IsActive, ct);
        var pickingMethod = policy?.PhysicalPickingMethod ?? InventoryPickingMethod.Manual;
        var availableLots = itemLots.Select(x => new { Lot = x, Available = Available(x.Id) })
            .Where(x => x.Available > 0m).ToList();
        if (pickingMethod == InventoryPickingMethod.FIFO)
        {
            var firstLot = availableLots.OrderBy(x => x.Lot.ReceivedAtUtc).ThenBy(x => x.Lot.Id).FirstOrDefault()?.Lot.Id;
            if (firstLot != lot.Id)
                return await InvalidAsync(orderId, "سیاست برداشت فیزیکی FIFO است؛ ابتدا قدیمی‌ترین بچ دارای موجودی آزاد در همین محل را رزرو کنید.", role, ct);
        }
        else if (pickingMethod == InventoryPickingMethod.FEFO)
        {
            var firstLot = availableLots.OrderBy(x => x.Lot.ExpiryDate ?? DateTime.MaxValue)
                .ThenBy(x => x.Lot.ReceivedAtUtc).ThenBy(x => x.Lot.Id).FirstOrDefault()?.Lot.Id;
            if (firstLot != lot.Id)
                return await InvalidAsync(orderId, "سیاست برداشت فیزیکی FEFO است؛ ابتدا بچ با نزدیک‌ترین تاریخ انقضا را رزرو کنید.", role, ct);
        }

        var existing = await db.SalesOrderReservations.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.SalesOrderId == order.Id && x.SalesOrderLineId == line.Id
            && x.InventoryLotId == lot.Id && x.WarehouseLocationId == location.Id, ct);
        var now = DateTime.UtcNow;
        if (existing is not null)
        {
            if (existing.Status == SalesOrderReservationStatus.Consumed)
                return await InvalidAsync(orderId, "رزرو مصرف‌شده قابل فعال‌سازی مجدد نیست.", role, ct);
            existing.Quantity = existing.Status == SalesOrderReservationStatus.Active ? existing.Quantity + quantity : quantity;
            existing.Status = SalesOrderReservationStatus.Active;
            existing.ReservedAtUtc = now;
            existing.ReleasedAtUtc = null;
            existing.ConsumedAtUtc = null;
        }
        else
        {
            db.SalesOrderReservations.Add(new SalesOrderReservation
            {
                CompanyId = companyId, SalesOrderId = order.Id, SalesOrderLineId = line.Id,
                InventoryItemId = line.InventoryItemId, InventoryLotId = lot.Id, WarehouseLocationId = location.Id,
                Quantity = quantity, Status = SalesOrderReservationStatus.Active,
                CreatedByUserId = UserId, ReservedAtUtc = now
            });
        }

        db.SalesOrderAuditEvents.Add(new SalesOrderAuditEvent
        {
            CompanyId = companyId, SalesOrderId = order.Id, ActionKey = "LotReserved",
            PreviousStatus = order.Status, NewStatus = order.Status,
            Details = $"LineId={line.Id};LotId={lot.Id};LocationId={location.Id};Quantity={quantity}",
            UserId = UserId, OccurredAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["SalesNotice"] = "رزرو بچ برای ردیف سفارش ثبت شد.";
        return RedirectToPage(new { id = order.Id });
    }

    public async Task<IActionResult> OnPostReleaseReservationAsync(long orderId, long reservationId, CancellationToken ct)
    {
        var role = await RoleAsync();
        if (!CanReserveRole(role)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.SalesOrders.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == orderId, ct);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Draft)
            return await InvalidAsync(orderId, "فقط رزروهای سفارش پیش‌نویس قابل آزادسازی هستند.", role, ct);
        var reservation = await db.SalesOrderReservations.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.SalesOrderId == order.Id && x.Id == reservationId
            && x.Status == SalesOrderReservationStatus.Active, ct);
        if (reservation is null) return NotFound();
        var now = DateTime.UtcNow;
        reservation.Status = SalesOrderReservationStatus.Released;
        reservation.ReleasedAtUtc = now;
        db.SalesOrderAuditEvents.Add(new SalesOrderAuditEvent
        {
            CompanyId = companyId, SalesOrderId = order.Id, ActionKey = "ReservationReleased",
            PreviousStatus = order.Status, NewStatus = order.Status,
            Details = $"ReservationId={reservation.Id};Quantity={reservation.Quantity}",
            UserId = UserId, OccurredAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["SalesNotice"] = "رزرو انتخاب‌شده آزاد شد.";
        return RedirectToPage(new { id = order.Id });
    }

    public async Task<IActionResult> OnPostConfirmAsync(long orderId, CancellationToken ct)
    {
        var role = await RoleAsync();
        if (!CanManageRole(role)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.SalesOrders.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == orderId, ct);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Draft || order.CreatedByUserId == UserId)
            return await InvalidAsync(orderId, "تأیید سفارش فقط توسط کاربری غیر از ثبت‌کننده و روی سفارش پیش‌نویس مجاز است.", role, ct);
        var customer = await db.CrmCustomers.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == order.CustomerId && x.Status == CrmCustomerStatus.Active, ct);
        if (customer is null)
            return await InvalidAsync(orderId, "مشتری سفارش دیگر فعال نیست؛ تأیید سفارش مجاز نیست.", role, ct);

        var activeReservations = await db.SalesOrderReservations
            .Where(x => x.CompanyId == companyId && x.SalesOrderId == order.Id && x.Status == SalesOrderReservationStatus.Active)
            .ToListAsync(ct);
        foreach (var line in order.Lines)
        {
            var reserved = activeReservations.Where(x => x.SalesOrderLineId == line.Id).Sum(x => x.Quantity);
            if (reserved != line.QuantityOrdered)
                return await InvalidAsync(orderId, $"رزرو ردیف {line.LineNumber} کامل نیست. مقدار سفارش: {line.QuantityOrdered:N3}؛ مقدار رزروشده: {reserved:N3}.", role, ct);
        }

        var lotIds = activeReservations.Select(x => x.InventoryLotId).Distinct().ToArray();
        var locationIds = activeReservations.Select(x => x.WarehouseLocationId).Distinct().ToArray();
        var lots = await db.InventoryLots.Where(x => x.CompanyId == companyId && lotIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var locations = await db.WarehouseLocations.Where(x => x.CompanyId == companyId && locationIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var movements = await db.InventoryMovements.Where(x => x.CompanyId == companyId
            && lotIds.Contains(x.InventoryLotId ?? 0) && locationIds.Contains(x.WarehouseLocationId)).ToListAsync(ct);
        var productionReservations = await db.ProductionMaterialReservations.Where(x => x.CompanyId == companyId
            && lotIds.Contains(x.InventoryLotId) && locationIds.Contains(x.WarehouseLocationId)
            && x.Status == ProductionMaterialReservationStatus.Active).ToListAsync(ct);
        var allSalesReservations = await db.SalesOrderReservations.Where(x => x.CompanyId == companyId
            && lotIds.Contains(x.InventoryLotId) && locationIds.Contains(x.WarehouseLocationId)
            && x.Status == SalesOrderReservationStatus.Active).ToListAsync(ct);

        foreach (var group in activeReservations.GroupBy(x => new { x.InventoryLotId, x.WarehouseLocationId }))
        {
            if (!lots.TryGetValue(group.Key.InventoryLotId, out var lot) ||
                lot.QualityStatus != InventoryLotQualityStatus.Released ||
                (lot.ExpiryDate.HasValue && lot.ExpiryDate.Value.Date < DateTime.UtcNow.Date) ||
                !locations.TryGetValue(group.Key.WarehouseLocationId, out var location) || !location.IsActive)
                return await InvalidAsync(orderId, "یکی از بچ‌های رزروشده دیگر آزاد/معتبر نیست یا محل انبار غیرفعال شده است.", role, ct);

            var balance = movements.Where(x => x.InventoryLotId == group.Key.InventoryLotId
                    && x.WarehouseLocationId == group.Key.WarehouseLocationId)
                .Sum(x => x.Type is InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease ? x.Quantity : -x.Quantity);
            var productionReserved = productionReservations.Where(x => x.InventoryLotId == group.Key.InventoryLotId
                    && x.WarehouseLocationId == group.Key.WarehouseLocationId).Sum(x => x.Quantity);
            var salesReserved = allSalesReservations.Where(x => x.InventoryLotId == group.Key.InventoryLotId
                    && x.WarehouseLocationId == group.Key.WarehouseLocationId).Sum(x => x.Quantity);
            if (balance - productionReserved < salesReserved)
                return await InvalidAsync(orderId, "موجودی بچ پس از کسر رزروهای تولید و فروش با رزروهای ثبت‌شده تطبیق ندارد.", role, ct);
        }

        var now = DateTime.UtcNow;
        order.Status = SalesOrderStatus.Confirmed;
        order.ConfirmedByUserId = UserId;
        order.ConfirmedAtUtc = now;
        db.SalesOrderAuditEvents.Add(new SalesOrderAuditEvent
        {
            CompanyId = companyId, SalesOrderId = order.Id, ActionKey = "OrderConfirmed",
            PreviousStatus = SalesOrderStatus.Draft, NewStatus = SalesOrderStatus.Confirmed,
            Details = $"Reservations={activeReservations.Count};GrandTotal={order.GrandTotal} {order.CurrencyCode}",
            UserId = UserId, OccurredAtUtc = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "sales.order.confirmed",
            Description = $"Sales order {order.OrderNumber} confirmed after lot reservation.",
            EntityType = nameof(SalesOrder), EntityId = order.Id.ToString(), OccurredAt = now
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["SalesNotice"] = "سفارش فروش پس از کنترل کامل رزروها تأیید شد.";
        return RedirectToPage(new { id = order.Id });
    }

    public async Task<IActionResult> OnPostCancelAsync(long orderId, CancellationToken ct)
    {
        var role = await RoleAsync();
        if (!CanManageRole(role)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.SalesOrders.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == orderId, ct);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Draft)
            return await InvalidAsync(orderId, "لغو فقط برای سفارش پیش‌نویس و قبل از تأیید مجاز است.", role, ct);
        var now = DateTime.UtcNow;
        var reservations = await db.SalesOrderReservations.Where(x => x.CompanyId == companyId
            && x.SalesOrderId == order.Id && x.Status == SalesOrderReservationStatus.Active).ToListAsync(ct);
        foreach (var reservation in reservations)
        {
            reservation.Status = SalesOrderReservationStatus.Released;
            reservation.ReleasedAtUtc = now;
        }
        order.Status = SalesOrderStatus.Cancelled;
        db.SalesOrderAuditEvents.Add(new SalesOrderAuditEvent
        {
            CompanyId = companyId, SalesOrderId = order.Id, ActionKey = "OrderCancelled",
            PreviousStatus = SalesOrderStatus.Draft, NewStatus = SalesOrderStatus.Cancelled,
            Details = $"ReleasedReservations={reservations.Count}",
            UserId = UserId, OccurredAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["SalesNotice"] = "سفارش پیش‌نویس لغو و رزروهای آن آزاد شد.";
        return RedirectToPage(new { id = order.Id });
    }

    private async Task<IActionResult> InvalidAsync(long orderId, string message, string? role, CancellationToken ct)
    {
        ModelState.AddModelError(string.Empty, message);
        if (!await LoadAsync(orderId, role, ct)) return NotFound();
        return Page();
    }

    private async Task<bool> LoadAsync(long id, string? role, CancellationToken ct = default)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return false;
        Order = await db.SalesOrders.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (Order is null) return false;

        CanManage = CanManageRole(role);
        CanReserve = CanReserveRole(role);
        var reservations = await (from reservation in db.SalesOrderReservations.AsNoTracking()
                                  join lot in db.InventoryLots.AsNoTracking()
                                      on new { reservation.CompanyId, reservation.InventoryItemId, reservation.InventoryLotId }
                                      equals new { lot.CompanyId, lot.InventoryItemId, InventoryLotId = lot.Id }
                                  join location in db.WarehouseLocations.AsNoTracking()
                                      on new { reservation.CompanyId, reservation.WarehouseLocationId }
                                      equals new { location.CompanyId, WarehouseLocationId = location.Id }
                                  join item in db.InventoryItems.AsNoTracking()
                                      on new { reservation.CompanyId, reservation.InventoryItemId }
                                      equals new { item.CompanyId, item.Id }
                                  where reservation.CompanyId == companyId && reservation.SalesOrderId == Order.Id
                                  orderby reservation.ReservedAtUtc descending
                                  select new ReservationRow(reservation.Id, reservation.SalesOrderLineId, item.Sku,
                                      lot.LotCode, location.Name, reservation.Quantity, reservation.Status,
                                      PersianDateFormatter.FormatLocal(reservation.ReservedAtUtc, true))).ToListAsync(ct);
        Reservations = reservations;

        var reservedByLine = await db.SalesOrderReservations.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.SalesOrderId == Order.Id && x.Status == SalesOrderReservationStatus.Active)
            .GroupBy(x => x.SalesOrderLineId)
            .Select(g => new { LineId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.LineId, x => x.Quantity, ct);
        Lines = Order.Lines.OrderBy(x => x.LineNumber)
            .Select(x => new LineRow(x, reservedByLine.TryGetValue(x.Id, out var quantity) ? quantity : 0m)).ToList();

        if (Order.Status == SalesOrderStatus.Draft)
        {
            var itemIds = Order.Lines.Select(x => x.InventoryItemId).Distinct().ToArray();
            var lots = await db.InventoryLots.AsNoTracking().Include(x => x.InventoryItem)
                .Where(x => x.CompanyId == companyId && itemIds.Contains(x.InventoryItemId)
                    && x.QualityStatus == InventoryLotQualityStatus.Released
                    && (x.ExpiryDate == null || x.ExpiryDate >= DateTime.UtcNow.Date))
                .ToListAsync(ct);
            var locations = await db.WarehouseLocations.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.IsActive).ToListAsync(ct);
            var lotIds = lots.Select(x => x.Id).ToArray();
            var locationIds = locations.Select(x => x.Id).ToArray();
            var movements = await db.InventoryMovements.AsNoTracking()
                .Where(x => x.CompanyId == companyId && lotIds.Contains(x.InventoryLotId ?? 0)
                    && locationIds.Contains(x.WarehouseLocationId)).ToListAsync(ct);
            var productionReservations = await db.ProductionMaterialReservations.AsNoTracking()
                .Where(x => x.CompanyId == companyId && lotIds.Contains(x.InventoryLotId)
                    && locationIds.Contains(x.WarehouseLocationId) && x.Status == ProductionMaterialReservationStatus.Active)
                .ToListAsync(ct);
            var salesReservations = await db.SalesOrderReservations.AsNoTracking()
                .Where(x => x.CompanyId == companyId && lotIds.Contains(x.InventoryLotId)
                    && locationIds.Contains(x.WarehouseLocationId) && x.Status == SalesOrderReservationStatus.Active)
                .ToListAsync(ct);

            var options = new List<LotLocationOption>();
            foreach (var lot in lots)
            foreach (var location in locations)
            {
                var balance = movements.Where(x => x.InventoryLotId == lot.Id && x.WarehouseLocationId == location.Id)
                    .Sum(x => x.Type is InventoryMovementType.Receipt or InventoryMovementType.AdjustmentIncrease ? x.Quantity : -x.Quantity);
                var productionReserved = productionReservations.Where(x => x.InventoryLotId == lot.Id && x.WarehouseLocationId == location.Id).Sum(x => x.Quantity);
                var salesReserved = salesReservations.Where(x => x.InventoryLotId == lot.Id && x.WarehouseLocationId == location.Id).Sum(x => x.Quantity);
                var available = balance - productionReserved - salesReserved;
                if (available <= 0m) continue;
                var sku = lot.InventoryItem?.Sku ?? lot.InventoryItemId.ToString(CultureInfo.InvariantCulture);
                var label = $"بچ {lot.LotCode} | {sku} | {location.Name} | آزاد {available:N3} | بهای {lot.UnitCost:N2} {lot.CurrencyCode}";
                options.Add(new LotLocationOption(lot.Id, location.Id, lot.InventoryItemId, $"{lot.Id}:{location.Id}", label, available));
            }
            LotOptions = options;
        }

        var allReserved = Lines.Count > 0 && Lines.All(x => x.ReservedQuantity == x.Line.QuantityOrdered);
        CanConfirm = CanManage && Order.Status == SalesOrderStatus.Draft && Order.CreatedByUserId != UserId && allReserved;
        return true;
    }
}
