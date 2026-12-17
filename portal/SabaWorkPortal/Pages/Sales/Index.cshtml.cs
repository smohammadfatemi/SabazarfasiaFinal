using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.Sales;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record TypeSummary(int Code, int Documents);
    public sealed record DocumentRow(string Number, string PersianDate, string Customer, int SourceType,
        decimal Total, int CurrencyId, bool Cancelled, bool Committed, string Description);

    public bool HasSnapshot { get; private set; }
    public int FiscalPeriodId { get; private set; } = 21;
    public string SnapshotLabel { get; private set; } = "وب‌سرویس زنده فروش هنوز متصل نشده است.";
    public int CustomerCount { get; private set; }
    public int ProductCount { get; private set; }
    public int SalesOrderCount { get; private set; }
    public int ShipmentCount { get; private set; }
    public int SettlementCount { get; private set; }
    public int DocumentCount { get; private set; }
    public IReadOnlyList<TypeSummary> TypeSummaries { get; private set; } = [];
    public IReadOnlyList<DocumentRow> RecentDocuments { get; private set; } = [];
    public IReadOnlyList<(int CurrencyId, decimal Amount)> AmountsByCurrency { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int fiscalPeriodId = 21, CancellationToken ct = default)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        FiscalPeriodId = fiscalPeriodId > 0 ? fiscalPeriodId : 21;

        var batch = await db.FinanceTadbirImportBatches.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.SourceSystem == "Tadbir-Sales-Snapshot" && x.Status == "Completed")
            .OrderByDescending(x => x.ImportedAtUtc)
            .Select(x => new { x.Id, x.ImportedAtUtc, x.ImportedRowCount, x.ImportedTableCount })
            .FirstOrDefaultAsync(ct);

        if (batch is null)
        {
            SnapshotLabel = "اتصال زنده وب‌سرویس فروش تدبیر هنوز آماده بهره‌برداری نیست؛ آرشیو تاریخی در داشبورد عملیاتی استفاده نمی‌شود.";
            return Page();
        }

        HasSnapshot = true;
        SnapshotLabel = $"نسخه آرشیوی تدبیر · {ToPersianDate(batch.ImportedAtUtc)} {batch.ImportedAtUtc:HH:mm} · {batch.ImportedRowCount:N0} ردیف از {batch.ImportedTableCount:N0} جدول";

        var rows = db.FinanceTadbirImportRows.AsNoTracking().Where(x => x.CompanyId == companyId && x.BatchId == batch.Id);
        CustomerCount = await rows.CountAsync(x => x.SourceTable == "__Customer__" && x.SourceFiscalPeriodId == FiscalPeriodId, ct);
        ProductCount = await rows.CountAsync(x => x.SourceTable == "__Merchandise__" && x.SourceFiscalPeriodId == FiscalPeriodId, ct);
        SalesOrderCount = await rows.CountAsync(x => x.SourceTable == "__SalesOrder__" && x.SourceFiscalPeriodId == FiscalPeriodId, ct);
        ShipmentCount = await rows.CountAsync(x => x.SourceTable == "__Shipment__" && x.SourceFiscalPeriodId == FiscalPeriodId, ct);
        SettlementCount = await rows.CountAsync(x => x.SourceTable == "__SPTasvie__" && x.SourceFiscalPeriodId == FiscalPeriodId, ct);

        var payloads = await rows.Where(x => x.SourceTable == "__SPFactor__" && x.SourceFiscalPeriodId == FiscalPeriodId)
            .OrderByDescending(x => x.Id).Select(x => x.PayloadJson).ToListAsync(ct);

        var parsed = payloads.Select(ParseDocument).Where(x => x is not null).Select(x => x!).ToList();
        DocumentCount = parsed.Count;
        TypeSummaries = parsed.GroupBy(x => x.SourceType).OrderBy(x => x.Key)
            .Select(g => new TypeSummary(g.Key, g.Count())).ToArray();
        AmountsByCurrency = parsed.GroupBy(x => x.CurrencyId).OrderBy(x => x.Key)
            .Select(g => (g.Key, g.Sum(x => x.Total))).ToArray();
        RecentDocuments = parsed.OrderByDescending(x => x.SortDate).Take(30)
            .Select(x => new DocumentRow(x.Number, x.PersianDate, x.Customer, x.SourceType,
                x.Total, x.CurrencyId, x.Cancelled, x.Committed, x.Description)).ToArray();

        return Page();
    }

    private sealed record ParsedDocument(string Number, DateTime SortDate, string PersianDate,
        string Customer, int SourceType, decimal Total, int CurrencyId, bool Cancelled,
        bool Committed, string Description);

    private static ParsedDocument? ParseDocument(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var date = ReadDate(root, "SPDate") ?? DateTime.MinValue;
            var number = ReadString(root, "FactorNo") ?? "—";
            return new ParsedDocument(number, date, date == DateTime.MinValue ? "—" : ToPersianDate(date),
                ReadString(root, "CustomerName") ?? "مشتری ثبت‌نشده",
                ReadInt(root, "FactorType"), ReadDecimal(root, "Total"),
                ReadInt(root, "CurrencyId"), ReadBool(root, "Cancelled"),
                ReadBool(root, "Committed"), ReadString(root, "SPDesc") ?? "");
        }
        catch (JsonException) { return null; }
    }

    private static string? ReadString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static int ReadInt(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.TryGetInt32(out var result) ? result : 0;

    private static bool ReadBool(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value)) return false;
        if (value.ValueKind == JsonValueKind.True) return true;
        if (value.ValueKind == JsonValueKind.False) return false;
        if (value.TryGetInt32(out var number)) return number != 0;
        return bool.TryParse(value.ToString(), out var parsed) && parsed;
    }

    private static decimal ReadDecimal(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value)) return 0;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number)) return number;
        return decimal.TryParse(value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
    }

    private static DateTime? ReadDate(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
        var raw = value.ToString();
        if (raw.StartsWith("/Date(", StringComparison.Ordinal) && raw.EndsWith(")/", StringComparison.Ordinal) &&
            long.TryParse(raw[6..^2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var milliseconds))
            return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime;
        return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? date : null;
    }

    private static string ToPersianDate(DateTime date)
    {
        var calendar = new PersianCalendar();
        return $"{calendar.GetYear(date):0000}/{calendar.GetMonth(date):00}/{calendar.GetDayOfMonth(date):00}";
    }
}
