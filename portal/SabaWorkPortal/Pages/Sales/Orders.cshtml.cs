using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Sales;

[Authorize]
public sealed class OrdersModel(PortalDbContext db, TadbirSalesBridgeClient tadbir) : PageModel
{
    public sealed class LineInput
    {
        public int? InventoryItemId { get; set; }
        public string ProductCode { get; set; } = "";
        public string Name { get; set; } = "";
        public string Unit { get; set; } = "عدد";
        public string Description { get; set; } = "";
        public decimal Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
    }
    public sealed record CustomerOption(int Id, string Name, string Organization);
    public sealed record OrderRow(int Id, string Number, string Customer, string Date, string DeliveryDate,
        string Currency, decimal Total, SalesOrderStatus Status, string Owner);
    public IReadOnlyList<CustomerOption> Customers { get; private set; } = [];
    public IReadOnlyList<OrderRow> Orders { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public int? CustomerId { get; set; }
    [BindProperty] public int CustomerIdInput { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "IRR";
    [BindProperty] public string RequestedDeliveryDate { get; set; } = "";
    [BindProperty] public string PaymentTerms { get; set; } = "";
    [BindProperty] public string DeliveryTerms { get; set; } = "";
    [BindProperty] public string Notes { get; set; } = "";
    [BindProperty] public List<LineInput> Lines { get; set; } = [new()];
    [BindProperty] public int OrderId { get; set; }
    [BindProperty] public SalesOrderStatus NewStatus { get; set; }
    [BindProperty] public string TransitionComment { get; set; } = "";
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private bool IsManager => User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");
    private static bool IsUnreadableLegacyText(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Contains('?') || value.Contains('\uFFFD')
        || value.Any(character => "±„¹ƒ‰†‡‚…".Contains(character));

    public async Task<IActionResult> OnGetAsync(string? notice = null, string? error = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        Notice = notice switch { "created" => "سفارش فروش در پایگاه پورتال ثبت شد.", "updated" => "گردش وضعیت سفارش ثبت شد.", _ => null };
        Error = error switch { "invalid" => "اطلاعات سفارش یا ردیف‌های کالا معتبر نیست.", "transition" => "این تغییر وضعیت برای سفارش انتخاب‌شده مجاز نیست.", "forbidden" => "برای این عملیات مجوز کافی ندارید.", _ => null };
        await LoadAsync(companyId, ct);
        return Page();
    }

    // Tadbir master data must be read through the approved live web-service contract.
    // Until that endpoint is configured and verified, do not search legacy/local imported catalog rows.
    public async Task<IActionResult> OnGetProductSearchAsync(string? term, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Trim().Length < 2)
            return new JsonResult(Array.Empty<object>());
        try
        {
            using var document = await tadbir.GetAsync("products", 21, term.Trim(), 1, 20, ct);
            if (document is null)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "tadbir_bridge_unavailable" });

            var items = TadbirSalesBridgeClient.ReadItems(document).Select(item =>
            {
                string Read(string key) => item.TryGetProperty(key, out var value) && value.ValueKind != System.Text.Json.JsonValueKind.Null
                    ? value.ToString() : "";
                return new
                {
                    id = Read("Id"),
                    name = IsUnreadableLegacyText(Read("Name")) ? $"نام ناخوانا در منبع · کد {Read("Code")}" : Read("Name"),
                    sku = Read("Code"),
                    unit = string.IsNullOrWhiteSpace(Read("UnitId")) ? "عدد" : Read("UnitId")
                };
            }).ToArray();
            return new JsonResult(items);
        }
        catch
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "tadbir_bridge_unavailable" });
        }
    }


    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        CurrencyCode = (CurrencyCode ?? "").Trim().ToUpperInvariant();
        PaymentTerms = (PaymentTerms ?? "").Trim();
        DeliveryTerms = (DeliveryTerms ?? "").Trim();
        Notes = (Notes ?? "").Trim();
        var lines = (Lines ?? []).Where(x => x.InventoryItemId.HasValue || !string.IsNullOrWhiteSpace(x.Name)).ToList();
        if (!System.Text.RegularExpressions.Regex.IsMatch(CurrencyCode, "^[A-Z]{3}$") ||
            PaymentTerms.Length > 500 || DeliveryTerms.Length > 500 || Notes.Length > 4000 ||
            lines.Count is < 1 or > 100 || lines.Any(x => x.Quantity <= 0 || x.UnitPrice < 0 || x.Discount < 0 || x.Tax < 0 ||
                x.Discount > x.Quantity * x.UnitPrice || x.Name.Trim().Length > 200 || x.Description.Length > 2000))
            return RedirectToPage(new { error = "invalid" });

        DateTime? deliveryUtc = null;
        if (!string.IsNullOrWhiteSpace(RequestedDeliveryDate))
        {
            if (!TryParsePersianDate(RequestedDeliveryDate.Trim(), out var parsed))
                return RedirectToPage(new { error = "invalid" });
            deliveryUtc = DateTime.SpecifyKind(parsed, DateTimeKind.Local).ToUniversalTime();
        }

        var customer = await db.CrmCustomers.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == CustomerIdInput, ct);
        if (customer is null) return RedirectToPage(new { error = "invalid" });
        // Product master data is searched live from Tadbir; order entries and snapshots are stored only in the Portal.


        var now = DateTime.UtcNow;
        var order = new SalesOrder
        {
            CompanyId = companyId, OrderNumber = "TMP-" + Guid.NewGuid().ToString("N"),
            CustomerId = customer.Id, Source = SalesOrderSource.Manual, Status = SalesOrderStatus.Draft,
            CurrencyCode = CurrencyCode, OrderDateUtc = now, RequestedDeliveryDateUtc = deliveryUtc,
            PaymentTerms = PaymentTerms, DeliveryTerms = DeliveryTerms, Notes = Notes,
            OwnerUserId = UserId, CreatedByUserId = UserId, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        decimal subtotal = 0, discountTotal = 0, taxTotal = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            var input = lines[i];
            InventoryItem? item = null;
            var name = item?.Name ?? input.Name.Trim();
            var sku = item?.Sku ?? input.ProductCode.Trim();
            var unit = item?.Unit ?? (string.IsNullOrWhiteSpace(input.Unit) ? "عدد" : input.Unit.Trim());
            var baseAmount = decimal.Round(input.Quantity * input.UnitPrice, 2);
            var lineTotal = decimal.Round(baseAmount - input.Discount + input.Tax, 2);
            subtotal += baseAmount; discountTotal += input.Discount; taxTotal += input.Tax;
            order.Lines.Add(new SalesOrderLine
            {
                CompanyId = companyId, LineNumber = i + 1, InventoryItemId = item?.Id,
                ProductCode = sku, ProductNameSnapshot = name, Unit = unit,
                Description = input.Description.Trim(), Quantity = input.Quantity, UnitPrice = input.UnitPrice,
                DiscountAmount = input.Discount, TaxAmount = input.Tax, LineTotal = lineTotal
            });
        }
        order.Subtotal = subtotal; order.DiscountTotal = discountTotal; order.TaxTotal = taxTotal;
        order.GrandTotal = subtotal - discountTotal + taxTotal;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.SalesOrders.Add(order);
        await db.SaveChangesAsync(ct);
        order.OrderNumber = $"SO-{companyId:D3}-{now:yyyyMMdd}-{order.Id:D6}";
        db.SalesOrderEvents.Add(new SalesOrderEvent
        {
            CompanyId = companyId, SalesOrderId = order.Id, ActorUserId = UserId,
            ActionKey = "created", NewStatus = SalesOrderStatus.Draft, OccurredAtUtc = now,
            Comment = "ثبت سفارش دستی در پورتال"
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return RedirectToPage(new { notice = "created" });
    }

    public async Task<IActionResult> OnPostTransitionAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var order = await db.SalesOrders.Include(x => x.Events)
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == OrderId, ct);
        if (order is null) return NotFound();
        if (!IsManager && order.OwnerUserId != UserId) return Forbid();
        var allowed = order.Status switch
        {
            SalesOrderStatus.Draft => NewStatus is SalesOrderStatus.Submitted or SalesOrderStatus.Cancelled,
            SalesOrderStatus.Submitted => NewStatus is SalesOrderStatus.CommercialApproved or SalesOrderStatus.Cancelled,
            SalesOrderStatus.CommercialApproved => NewStatus is SalesOrderStatus.FinanceApproved or SalesOrderStatus.Cancelled,
            SalesOrderStatus.FinanceApproved => NewStatus is SalesOrderStatus.Confirmed or SalesOrderStatus.Cancelled,
            SalesOrderStatus.Confirmed => NewStatus is SalesOrderStatus.PartiallyDelivered or SalesOrderStatus.Delivered or SalesOrderStatus.Cancelled,
            SalesOrderStatus.PartiallyDelivered => NewStatus is SalesOrderStatus.Delivered or SalesOrderStatus.Cancelled,
            _ => false
        };
        if (!allowed || (NewStatus is SalesOrderStatus.CommercialApproved or SalesOrderStatus.FinanceApproved or SalesOrderStatus.Confirmed) && !IsManager)
            return RedirectToPage(new { error = "transition" });
        var previous = order.Status; var now = DateTime.UtcNow;
        order.Status = NewStatus; order.UpdatedAtUtc = now;
        db.SalesOrderEvents.Add(new SalesOrderEvent
        {
            CompanyId = companyId, SalesOrderId = order.Id, ActorUserId = UserId,
            ActionKey = "status.changed", PreviousStatus = previous, NewStatus = NewStatus,
            Comment = (TransitionComment ?? "").Trim().Length > 1000 ? TransitionComment.Trim()[..1000] : (TransitionComment ?? "").Trim(),
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        return RedirectToPage(new { notice = "updated" });
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        Customers = await db.CrmCustomers.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Name).Select(x => new CustomerOption(x.Id, x.Name, x.Organization)).ToListAsync(ct);
        var query = db.SalesOrders.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (!IsManager) query = query.Where(x => x.OwnerUserId == UserId);
        var rows = await (from order in query
            join customer in db.CrmCustomers.AsNoTracking() on new { order.CompanyId, CustomerId = order.CustomerId } equals new { customer.CompanyId, CustomerId = customer.Id }
            orderby order.OrderDateUtc descending
            select new { order.Id, order.OrderNumber, Customer = customer.Name, order.OrderDateUtc,
                order.RequestedDeliveryDateUtc, order.CurrencyCode, order.GrandTotal, order.Status, order.OwnerUserId })
            .Take(300).ToListAsync(ct);
        Orders = rows.Select(x => new OrderRow(x.Id, x.OrderNumber, x.Customer, PersianDate(x.OrderDateUtc),
            x.RequestedDeliveryDateUtc.HasValue ? PersianDate(x.RequestedDeliveryDateUtc.Value) : "—",
            x.CurrencyCode, x.GrandTotal, x.Status, x.OwnerUserId)).ToArray();
    }

    public static string StatusLabel(SalesOrderStatus status) => status switch
    {
        SalesOrderStatus.Draft => "پیش‌نویس", SalesOrderStatus.Submitted => "ارسال برای بررسی",
        SalesOrderStatus.CommercialApproved => "تأیید بازرگانی", SalesOrderStatus.FinanceApproved => "تأیید مالی",
        SalesOrderStatus.Confirmed => "قطعی", SalesOrderStatus.PartiallyDelivered => "تحویل جزئی",
        SalesOrderStatus.Delivered => "تحویل کامل", SalesOrderStatus.Cancelled => "لغوشده", _ => status.ToString()
    };
    private static string PersianDate(DateTime date)
    {
        var c = new PersianCalendar();
        return $"{c.GetYear(date):0000}/{c.GetMonth(date):00}/{c.GetDayOfMonth(date):00}";
    }
    private static bool TryParsePersianDate(string value, out DateTime date)
    {
        date = default;
        value = value.Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3').Replace('۴','4')
            .Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9')
            .Replace('٠','0').Replace('١','1').Replace('٢','2').Replace('٣','3').Replace('٤','4')
            .Replace('٥','5').Replace('٦','6').Replace('٧','7').Replace('٨','8').Replace('٩','9');
        var parts = value.Split('/');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var y) || !int.TryParse(parts[1], out var m) || !int.TryParse(parts[2], out var d)) return false;
        try { date = new PersianCalendar().ToDateTime(y, m, d, 12, 0, 0, 0); return true; }
        catch (ArgumentOutOfRangeException) { return false; }
    }
}