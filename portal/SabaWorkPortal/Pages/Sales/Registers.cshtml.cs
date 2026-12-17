using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Sales;

[Authorize]
public sealed class RegistersModel(PortalDbContext db, TadbirSalesBridgeClient tadbir) : PageModel
{
    public sealed record RegisterOption(string Key, string Title, string Table);
    public sealed record RegisterRow(string Key, string Name, string Date, string Amount,
        string Status, string Description, string Extra);

    public static IReadOnlyList<RegisterOption> Options { get; } =
    [
        new("customers", "دفتر مشتریان", "__Customer__"),
        new("products", "کاتالوگ کالا و خدمات", "__Merchandise__"),
        new("orders", "سفارش‌های فروش", "__SalesOrder__"),
        new("invoices", "دفتر اسناد فاکتور", "__SPFactor__"),
        new("shipments", "ارسال و تحویل", "__Shipment__"),
        new("settlements", "تسویه اسناد", "__SPTasvie__"),
        new("balances", "مانده و وضعیت تسویه فاکتورها", "__SPBalance__"),
        new("checks", "چک‌های مرتبط با فروش", "__SPCHK__"),
        new("receipts", "دریافت‌های مشتریان", "__PayRcv__"),
        new("receipt-lines", "ردیف‌های دریافت و تخصیص", "__PayRcvArticle__"),
        new("discounts", "تخفیف‌های فروش", "__SalesDiscount__"),
        new("customer-discounts", "تخفیف مشتری و کالا", "__MerchCustDiscount__"),
        new("tax", "مالیات و عوارض فاکتورها", "__SPTaxExtraInfo__"),
        new("costs", "هزینه‌های جانبی اسناد", "__SPCost__"),
        new("stock-orders", "درخواست‌های خروج/تحویل انبار", "__StRcptOrder__"),
        new("return-links", "ارتباط ردیف‌های برگشت", "__SPRetArticleLink__"),
        new("installments", "اقساط قرارداد و فروش", "__Installment__"),
        new("contract-lines", "اقلام قراردادهای فروش", "__ContractArticle__"),
        new("prices", "لیست قیمت", "__SalesPrice__"),
        new("contracts", "قراردادهای فروش", "__Contract__")
    ];

    public string Kind { get; private set; } = "invoices";
    public string Title { get; private set; } = "دفتر اسناد فاکتور";
    public string? Search { get; private set; }
    public int FiscalPeriodId { get; private set; } = 21;
    public int PageNumber { get; private set; } = 1;
    public int PageSize { get; } = 50;
    public int TotalRows { get; private set; }
    public int PageCount => Math.Max(1, (int)Math.Ceiling(TotalRows / (double)PageSize));
    public string SnapshotLabel { get; private set; } = "";
    public bool IsLiveData { get; private set; }
    public IReadOnlyList<RegisterRow> Rows { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string? kind = "invoices", string? search = null,
        int page = 1, int fiscalPeriodId = 21, CancellationToken ct = default)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        Kind = Options.Any(x => x.Key == kind) ? kind! : "invoices";
        var option = Options.Single(x => x.Key == Kind);
        Title = option.Title;
        Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim()[..Math.Min(search.Trim().Length, 80)];
        PageNumber = Math.Max(1, page);
        FiscalPeriodId = fiscalPeriodId > 0 ? fiscalPeriodId : 21;

        var liveResource = Kind switch
        {
            "customers" => "customers",
            "products" => "products",
            "orders" => "orders",
            "invoices" => "invoices",
            "shipments" => "shipments",
            "settlements" => "settlements",
            "receipts" => "receipts",
            "discounts" => "discounts",
            "tax" => "tax-info",
            "costs" => "extra-costs",
            "return-links" => "returns",
            "installments" => "installments",
            "contract-lines" => "contract-items",
            "prices" => "price-lists",
            "contracts" => "contracts",
            "balances" => "balances",
            "checks" => "checks",
            "receipt-lines" => "receipt-lines",
            "customer-discounts" => "customer-discounts",
            "stock-orders" => "stock-orders",
            _ => null
        };

        if (liveResource is not null)
        {
            using var live = await tadbir.GetAsync(liveResource, FiscalPeriodId, Search, PageNumber, PageSize, ct);
            if (live is not null)
            {
                var items = TadbirSalesBridgeClient.ReadItems(live);
                Rows = items.Select(x => ParseRow(Kind, x.GetRawText()))
                    .Where(x => x is not null).Select(x => x!).ToArray();
                TotalRows = live.RootElement.TryGetProperty("count", out var countValue)
                    && countValue.TryGetInt32(out var count) ? count : Rows.Count;
                PageNumber = 1;
                SnapshotLabel = $"داده زنده تدبیر · دوره مالی {FiscalPeriodId} · فقط خواندنی · {TotalRows:N0} ردیف در صفحه";
                IsLiveData = true;
                return Page();
            }
        }

        var batch = await db.FinanceTadbirImportBatches.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.SourceSystem == "Tadbir-Sales-Snapshot" && x.Status == "Completed")
            .OrderByDescending(x => x.ImportedAtUtc)
            .Select(x => new { x.Id, x.ImportedAtUtc })
            .FirstOrDefaultAsync(ct);
        if (batch is null)
        {
            SnapshotLabel = "نسخه منتقل‌شده فروش هنوز تکمیل نشده است.";
            return Page();
        }

        var query = db.FinanceTadbirImportRows.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.BatchId == batch.Id &&
                        x.SourceTable == option.Table &&
                        (x.SourceFiscalPeriodId == FiscalPeriodId || x.SourceFiscalPeriodId == null));
        if (Search is not null) query = query.Where(x => x.PayloadJson.Contains(Search));

        TotalRows = await query.CountAsync(ct);
        var payloads = await query.OrderByDescending(x => x.Id)
            .Skip((PageNumber - 1) * PageSize).Take(PageSize)
            .Select(x => x.PayloadJson).ToListAsync(ct);
        Rows = payloads.Select(x => ParseRow(Kind, x)).Where(x => x is not null).Select(x => x!).ToArray();

        var pc = new PersianCalendar();
        SnapshotLabel = $"نسخه آرشیوی {pc.GetYear(batch.ImportedAtUtc):0000}/{pc.GetMonth(batch.ImportedAtUtc):00}/{pc.GetDayOfMonth(batch.ImportedAtUtc):00} · دوره مالی مبدأ {FiscalPeriodId}";
        return Page();
    }

    private static RegisterRow? ParseRow(string kind, string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            string? S(string key) => r.TryGetProperty(key, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : null;
            decimal D(string key) => r.TryGetProperty(key, out var v) &&
                (v.TryGetDecimal(out var n) || decimal.TryParse(v.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out n)) ? n : 0;
            int I(string key) => r.TryGetProperty(key, out var v) && v.TryGetInt32(out var n) ? n : 0;
            bool B(string key)
            {
                if (!r.TryGetProperty(key, out var v)) return false;
                if (v.ValueKind == JsonValueKind.True) return true;
                if (v.ValueKind == JsonValueKind.False) return false;
                if (v.TryGetInt32(out var n)) return n != 0;
                return bool.TryParse(v.ToString(), out var parsed) && parsed;
            }
            string Date(string key)
            {
                var raw = S(key);
                if (string.IsNullOrWhiteSpace(raw)) return "—";
                DateTime? date = null;
                if (raw.StartsWith("/Date(", StringComparison.Ordinal) && raw.EndsWith(")/", StringComparison.Ordinal) &&
                    long.TryParse(raw[6..^2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ms))
                    date = DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime;
                else if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
                    date = parsed;
                if (date is null) return "—";
                var pc = new PersianCalendar();
                return $"{pc.GetYear(date.Value):0000}/{pc.GetMonth(date.Value):00}/{pc.GetDayOfMonth(date.Value):00}";
            }

            return kind switch
            {
                "customers" => new(S("Id") ?? "—", S("Name") ?? "—",
                    string.Join(" · ", new[] { S("City"), S("Province") }.Where(x => !string.IsNullOrWhiteSpace(x))),
                    S("Credit") is null ? "—" : D("Credit").ToString("N0"),
                    B("Active") ? "فعال" : "غیرفعال",
                    S("Address") ?? "", S("PhoneNo") ?? S("MobileNo") ?? ""),
                "products" => new(S("Code") ?? S("Id") ?? "—", S("Name") ?? "—",
                    "—", $"موجودی {D("Inventory"):N0} · قیمت پایه {D("UnitPrice"):N0}",
                    "کد کالا: " + (S("Code") ?? "—"),
                    S("MDesc") ?? "", "گروه: " + string.Join("/", new[] { S("G1"), S("G2"), S("G3") }.Where(x => !string.IsNullOrWhiteSpace(x)))),
                "orders" => new(S("SONo") ?? S("Id") ?? "—", S("CustomerName") ?? "طرف حساب ثبت‌نشده",
                    Date("SODate"), D("Total").ToString("N0"),
                    B("Committed") ? "تأییدشده" : "تأییدنشده", S("SODesc") ?? "", "مشتری: " + (S("CustomerId") ?? "—")),
                "invoices" => new(S("FactorNo") ?? S("Id") ?? "—", S("CustomerName") ?? "طرف حساب ثبت‌نشده",
                    Date("SPDate"), D("Total").ToString("N0"),
                    $"کد نوع {I("FactorType")} · " + (B("Cancelled") ? "ابطال‌شده" : B("Committed") ? "تأییدشده" : "تأییدنشده"),
                    S("SPDesc") ?? "", "شناسه ارز: " + (S("CurrencyId") ?? "—")),
                "shipments" => new(S("ShipmentNo") ?? S("Id") ?? "—", S("CustomerName") ?? "طرف حساب ثبت‌نشده",
                    Date("ShipmentDate"), "—",
                    I("Cancelled") == 1 ? "ابطال‌شده" : I("Committed") == 1 ? "تأییدشده" : "تأییدنشده",
                    S("ShipmentDesc") ?? "", "روش ارسال: " + (S("SendWay") ?? "—")),
                "settlements" => new(S("SPId") ?? S("Id") ?? "—", "تسویه سند",
                    Date("VDate"), D("VAmount").ToString("N0"), "نوع مرجع: " + (S("RefType") ?? "—"),
                    S("VDesc") ?? "", "شناسه مرجع: " + (S("RefId") ?? "—")),
                "prices" => new(S("MerchId") ?? "—", "قیمت کالا",
                    "—", $"{D("Val1"):N0} · {D("Val2"):N0}", "نوع قیمت: " + (S("Type") ?? "—"), "", "دوره: " + (S("FPId") ?? "—")),
                "contracts" => new(S("ContNo") ?? S("Id") ?? "—", S("Subject") ?? "قرارداد فروش",
                    Date("ContDate"), D("TotalCost").ToString("N0"), S("Status") ?? "—", S("ContDesc") ?? "", "مشتری: " + (S("CustId") ?? "—")),
                "balances" => new(S("FactorNo") ?? S("SPId") ?? "—", S("CustomerName") ?? "مشتری",
                    Date("SPDate"), (D("Cash") + D("Check1") + D("PreCash") + D("PreCheck")).ToString("N0"),
                    "مانده و پیش‌دریافت", "وضعیت تسویه فاکتور", "سررسید: " + Date("ExpDate")),
                "checks" => new(S("ChkId") ?? "—", S("CustomerName") ?? "چک مرتبط با فاکتور",
                    Date("SPDate"), "—", "شناسه چک مبدأ", "ارتباط چک با فاکتور فروش", "فاکتور: " + (S("FactorNo") ?? "—")),
                "receipt-lines" => new(S("PNo") ?? S("PayId") ?? "—", S("PDesc") ?? "ردیف دریافت",
                    Date("PDate"), "—", "نوع دریافت: " + (S("PayType") ?? "—"),
                    "ردیف تخصیص رسید", "شناسه چک: " + (S("CheckId") ?? "—")),
                "customer-discounts" => new(S("MerchId") ?? "—", S("CustomerName") ?? "مشتری",
                    "—", D("Discount").ToString("N2"), "تخفیف اختصاصی مشتری",
                    "کالا: " + (S("Name") ?? "—"), "کد کالا: " + (S("Code") ?? "—")),
                "stock-orders" => new(S("RONo") ?? S("Id") ?? "—", S("RcvrName") ?? "درخواست خروج انبار",
                    Date("RODate"), "—", I("Committed") == 1 ? "تأییدشده" : "در انتظار تأیید",
                    S("RODesc") ?? "", "مرجع: " + (S("RefNo") ?? "—")),
                _ => new(S("Id") ?? S("SPId") ?? S("MerchId") ?? S("CustomerId") ?? "—",
                    S("Name") ?? S("CustomerName") ?? S("Description") ?? S("VDesc") ?? "رکورد مبدأ",
                    Date("SPDate") == "—" ? Date("VDate") : Date("SPDate"),
                    D("VAmount") != 0 ? D("VAmount").ToString("N0") : D("Amount") != 0 ? D("Amount").ToString("N0") : "—",
                    S("Status") ?? "اطلاعات خام مبدأ", S("SPDesc") ?? S("VDesc") ?? S("Description") ?? "",
                    string.Join(" · ", new[] { S("RefId"), S("FPId"), S("Type") }.Where(x => !string.IsNullOrWhiteSpace(x))))
            };
        }
        catch (JsonException) { return null; }
    }
}
