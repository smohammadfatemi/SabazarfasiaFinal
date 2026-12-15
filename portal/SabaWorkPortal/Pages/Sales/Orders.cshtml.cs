using System.Data;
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
public sealed class OrdersModel(PortalDbContext db) : PageModel
{
    public sealed record QuoteOption(int Id, string Number, string CustomerName, decimal Total, string Currency, string IssueDate);
    public sealed record OrderRow(long Id, string Number, string CustomerName, decimal Total, string Currency, SalesOrderStatus Status, string CreatedDate)
    {
        public string StatusLabel => Status switch
        {
            SalesOrderStatus.Draft => "پیش‌نویس؛ در انتظار رزرو",
            SalesOrderStatus.Confirmed => "تأیید و رزروشده",
            SalesOrderStatus.PartiallyShipped => "ارسال بخشی از سفارش",
            SalesOrderStatus.Shipped => "ارسال‌شده",
            SalesOrderStatus.Completed => "تکمیل‌شده",
            SalesOrderStatus.Cancelled => "لغوشده",
            _ => Status.ToString()
        };
    }

    public IReadOnlyList<QuoteOption> AcceptedQuotes { get; private set; } = [];
    public IReadOnlyList<OrderRow> Orders { get; private set; } = [];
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

    private bool CanManage(string? role) => IsSuperAdmin || role is "CompanyAdmin" or "SalesManager" or "CRMManager";
    
    public async Task<IActionResult> OnGetAsync()
    {
        var role = await RoleAsync();
        if (!CanManage(role)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();

        var quotes = await (from quote in db.CrmQuotations.AsNoTracking()
                            join customer in db.CrmCustomers.AsNoTracking()
                                on new { quote.CompanyId, Id = quote.CustomerId } equals new { customer.CompanyId, customer.Id }
                            where quote.CompanyId == companyId && quote.Status == CrmQuotationStatus.Accepted
                                && !db.SalesOrders.Any(order => order.CompanyId == companyId && order.QuotationId == quote.Id)
                            orderby quote.IssueDateUtc descending
                            select new { quote.Id, quote.DocumentNumber, Customer = string.IsNullOrWhiteSpace(customer.Organization) ? customer.Name : customer.Organization,
                                quote.GrandTotal, quote.CurrencyCode, quote.IssueDateUtc }).ToListAsync();
        AcceptedQuotes = quotes.Select(x => new QuoteOption(x.Id, x.DocumentNumber, x.Customer, x.GrandTotal,
            x.CurrencyCode, PersianDateFormatter.FormatLocal(x.IssueDateUtc))).ToList();

        var orders = await db.SalesOrders.AsNoTracking().Include(x => x.Customer)
            .Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(200).ToListAsync();
        Orders = orders.Select(x => new OrderRow(x.Id, x.OrderNumber, x.CustomerNameSnapshot,
            x.GrandTotal, x.CurrencyCode, x.Status, PersianDateFormatter.FormatLocal(x.CreatedAtUtc))).ToList();
        Notice = TempData["SalesNotice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostConvertQuoteAsync(int quotationId, CancellationToken ct)
    {
        var role = await RoleAsync();
        if (!CanManage(role)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var quotation = await db.CrmQuotations.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == quotationId, ct);
        if (quotation is null) return NotFound();
        if (quotation.Status != CrmQuotationStatus.Accepted)
            return await InvalidAsync("فقط پیش‌فاکتور پذیرفته‌شده مشتری قابل تبدیل به سفارش فروش است.", ct);

        var existing = await db.SalesOrders.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.QuotationId == quotation.Id, ct);
        if (existing is not null)
        {
            await tx.RollbackAsync(ct);
            return RedirectToPage("/Sales/OrderDetails", new { id = existing.Id });
        }

        var customer = await db.CrmCustomers.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == quotation.CustomerId, ct);
        if (customer is null || customer.Status != CrmCustomerStatus.Active)
            return await InvalidAsync("مشتری باید در دفتر مشتریان فعال باشد تا سفارش فروش ایجاد شود.", ct);
        if (quotation.Lines.Count == 0)
            return await InvalidAsync("پیش‌فاکتور پذیرفته‌شده فاقد ردیف کالا است.", ct);

        var skus = quotation.Lines.Select(x => (x.ProductCode ?? "").Trim().ToUpperInvariant()).Distinct().ToArray();
        if (skus.Any(string.IsNullOrWhiteSpace))
            return await InvalidAsync("همه ردیف‌های پیش‌فاکتور باید کد کالای قابل ردیابی داشته باشند.", ct);
        if (quotation.Lines.Any(x => x.Quantity <= 0m || x.UnitPrice < 0m || x.DiscountAmount < 0m ||
            x.TaxAmount < 0m || x.FeesAmount < 0m || x.LineTotal < 0m))
            return await InvalidAsync("مقادیر یا مبالغ یکی از ردیف‌های پیش‌فاکتور معتبر نیست.", ct);

        var items = await db.InventoryItems.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && skus.Contains(x.Sku))
            .ToListAsync(ct);
        var itemBySku = items.ToDictionary(x => x.Sku, StringComparer.OrdinalIgnoreCase);
        var missing = skus.Where(x => !itemBySku.ContainsKey(x)).ToArray();
        if (missing.Length > 0)
            return await InvalidAsync("برای کد(های) کالای زیر، کالای فعال در انبار ثبت نشده است: " + string.Join("، ", missing), ct);

        var lineTotal = decimal.Round(quotation.Lines.Sum(x => x.LineTotal), 2, MidpointRounding.AwayFromZero);
        if (lineTotal != decimal.Round(quotation.GrandTotal, 2, MidpointRounding.AwayFromZero))
            return await InvalidAsync("جمع ردیف‌های پیش‌فاکتور با مبلغ نهایی آن تطبیق ندارد؛ ابتدا پیش‌فاکتور را اصلاح کنید.", ct);

        var now = DateTime.UtcNow;
        var order = new SalesOrder
        {
            CompanyId = companyId,
            OrderNumber = $"SO-{now:yyMMdd}-{Guid.NewGuid():N}"[..19].ToUpperInvariant(),
            QuotationId = quotation.Id,
            CustomerId = customer.Id,
            CustomerNameSnapshot = string.IsNullOrWhiteSpace(customer.Organization) ? customer.Name : customer.Organization,
            BuyerContactSnapshot = string.IsNullOrWhiteSpace(quotation.BuyerContact) ? null : quotation.BuyerContact,
            CurrencyCode = quotation.CurrencyCode,
            PaymentTermsSnapshot = quotation.PaymentTerms,
            DeliveryTermsSnapshot = quotation.DeliveryTerms,
            Subtotal = quotation.Subtotal,
            DiscountTotal = quotation.DiscountTotal,
            TaxTotal = quotation.TaxTotal,
            FeesTotal = quotation.FeesTotal,
            GrandTotal = quotation.GrandTotal,
            Status = SalesOrderStatus.Draft,
            CreatedByUserId = UserId,
            CreatedAtUtc = now
        };

        foreach (var quoteLine in quotation.Lines.OrderBy(x => x.LineNumber))
        {
            var sku = quoteLine.ProductCode!.Trim().ToUpperInvariant();
            var item = itemBySku[sku];
            order.Lines.Add(new SalesOrderLine
            {
                CompanyId = companyId,
                SalesOrder = order,
                QuotationLineId = quoteLine.Id,
                LineNumber = quoteLine.LineNumber,
                InventoryItemId = item.Id,
                ProductCodeSnapshot = sku,
                ProductNameSnapshot = quoteLine.ProductNameSnapshot,
                DescriptionSnapshot = quoteLine.Description,
                UnitSnapshot = quoteLine.Unit,
                QuantityOrdered = quoteLine.Quantity,
                QuantityShipped = 0m,
                UnitPrice = quoteLine.UnitPrice,
                DiscountAmount = quoteLine.DiscountAmount,
                TaxAmount = quoteLine.TaxAmount,
                FeesAmount = quoteLine.FeesAmount,
                LineTotal = quoteLine.LineTotal
            });
        }

        db.SalesOrders.Add(order);
        try
        {
            await db.SaveChangesAsync(ct);
            db.SalesOrderAuditEvents.Add(new SalesOrderAuditEvent
            {
                CompanyId = companyId, SalesOrderId = order.Id, ActionKey = "ConvertedFromAcceptedQuotation",
                NewStatus = SalesOrderStatus.Draft,
                Details = $"QuotationId={quotation.Id};QuotationNumber={quotation.DocumentNumber};Lines={order.Lines.Count};Total={order.GrandTotal} {order.CurrencyCode}",
                UserId = UserId, OccurredAtUtc = now
            });
            db.ActivityLogs.Add(new PortalActivityLog
            {
                UserId = UserId, ActionKey = "sales.order.created",
                Description = $"Sales order {order.OrderNumber} converted from accepted quotation {quotation.DocumentNumber}.",
                EntityType = nameof(SalesOrder), EntityId = order.Id.ToString(), OccurredAt = now
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            return await InvalidAsync("سفارش فروش ایجاد نشد؛ احتمالاً پیش‌فاکتور قبلاً تبدیل شده یا کد کالا تکراری/نامعتبر است.", ct);
        }

        return RedirectToPage("/Sales/OrderDetails", new { id = order.Id });
    }

    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        ModelState.AddModelError(string.Empty, message);
        if (db.CurrentCompanyId is int companyId && companyId > 0)
        {
            var quotes = await (from quote in db.CrmQuotations.AsNoTracking()
                                join customer in db.CrmCustomers.AsNoTracking()
                                    on new { quote.CompanyId, Id = quote.CustomerId } equals new { customer.CompanyId, customer.Id }
                                where quote.CompanyId == companyId && quote.Status == CrmQuotationStatus.Accepted
                                    && !db.SalesOrders.Any(order => order.CompanyId == companyId && order.QuotationId == quote.Id)
                                orderby quote.IssueDateUtc descending
                                select new { quote.Id, quote.DocumentNumber, Customer = string.IsNullOrWhiteSpace(customer.Organization) ? customer.Name : customer.Organization,
                                    quote.GrandTotal, quote.CurrencyCode, quote.IssueDateUtc }).ToListAsync(ct);
            AcceptedQuotes = quotes.Select(x => new QuoteOption(x.Id, x.DocumentNumber, x.Customer, x.GrandTotal,
                x.CurrencyCode, PersianDateFormatter.FormatLocal(x.IssueDateUtc))).ToList();
        }
        return Page();
    }
}
