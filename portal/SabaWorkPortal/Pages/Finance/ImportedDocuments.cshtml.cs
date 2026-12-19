using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class ImportedDocumentsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    public FinanceTadbirImportBatch? Batch { get; private set; }
    public IReadOnlyList<ImportedDocumentRow> Documents { get; private set; } = [];
    public IReadOnlyList<ImportedLineRow> Lines { get; private set; } = [];
    public ImportedDocumentRow? Selected { get; private set; }
    public int TotalCount { get; private set; }
    public int PageNumber { get; private set; } = 1;
    public string Search { get; private set; } = "";
    public string? Error { get; private set; }
    public sealed record ImportedDocumentRow(string SourceId, int Number, DateTime? Date, int PeriodId, bool Committed, bool Balanced, int Type, string Description, int LineCount, decimal Debit, decimal Credit);
    public sealed record ImportedLineRow(int Number, string AccountCode, int DetailAccountId, int CostCenterId, int ProjectId, decimal Debit, decimal Credit, string Description);

    public async Task<IActionResult> OnGetAsync(string? q, int? id, int page = 1, CancellationToken ct = default)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        // A later broad import may not include the accounting voucher tables.
        // Choose the latest completed read-only batch that actually has both headers and lines.
        Batch = await db.FinanceTadbirImportBatches.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == "Completed" && x.IsReadOnlyArchive
                && db.FinanceTadbirImportRows.Any(r => r.CompanyId == companyId
                    && r.BatchId == x.Id && r.SourceTable == "__Transaction__" && r.SourceKey != "0")
                && db.FinanceTadbirImportRows.Any(r => r.CompanyId == companyId
                    && r.BatchId == x.Id && r.SourceTable == "__Article__" && r.ParentSourceKey != "0"))
            .OrderByDescending(x => x.ImportedAtUtc).FirstOrDefaultAsync(ct);
        if (Batch is null)
        {
            Error = "هنوز اسناد تدبیر به پورتال منتقل نشده‌اند.";
            return Page();
        }

        if (id is > 0)
        {
            var header = await db.FinanceTadbirImportRows.AsNoTracking().FirstOrDefaultAsync(
                x => x.CompanyId == companyId && x.BatchId == Batch.Id && x.SourceTable == "__Transaction__" && x.SourceKey == id.Value.ToString(), ct);
            if (header is null) return NotFound();
            Selected = ParseHeader(header.SourceKey, header.PayloadJson);
            var lineRows = await db.FinanceTadbirImportRows.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.BatchId == Batch.Id && x.SourceTable == "__Article__" && x.ParentSourceKey == id.Value.ToString())
                .OrderBy(x => x.SourceKey).ToListAsync(ct);
            Lines = lineRows.Select(x => ParseLine(x.PayloadJson)).ToList();
            return Page();
        }

        Search = q?.Trim() ?? "";
        PageNumber = Math.Max(1, page);
        var query = db.FinanceTadbirImportRows.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.BatchId == Batch.Id && x.SourceTable == "__Transaction__");
        if (Search.Length > 0)
            query = query.Where(x => x.PayloadJson.Contains(Search));
        query = query.Where(x => x.SourceKey != "0");
        TotalCount = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.Id)
            .Skip((PageNumber - 1) * 50).Take(50).ToListAsync(ct);
        Documents = rows.Select(x => ParseHeader(x.SourceKey, x.PayloadJson)).ToList();
        return Page();
    }

    private static ImportedDocumentRow ParseHeader(string sourceId, string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new ImportedDocumentRow(sourceId,
            Int(root, "SanadNo"), Date(root, "TDate"), Int(root, "FPId"),
            Bool(root, "Committed"), Bool(root, "Balanced"), Int(root, "Type"),
            Str(root, "TDesc"), Int(root, "SabtCount"), Decimal(root, "Debit"), Decimal(root, "Credit"));
    }

    private static ImportedLineRow ParseLine(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new ImportedLineRow(Int(root, "ANo"), Str(root, "AccountId"), Int(root, "FAccId"),
            Int(root, "CostCenter"), Int(root, "Project"), Decimal(root, "Debit"), Decimal(root, "Credit"), Str(root, "ADesc"));
    }

    private static string Str(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : "";
    private static int Int(JsonElement e, string n) => int.TryParse(Str(e, n), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0;
    private static decimal Decimal(JsonElement e, string n) => decimal.TryParse(Str(e, n), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0m;
    private static bool Bool(JsonElement e, string n) => Int(e, n) == 1;
    private static DateTime? Date(JsonElement e, string n)
    {
        var value = Str(e, n);
        if (value.StartsWith("/Date(", StringComparison.Ordinal) && value.EndsWith(")/", StringComparison.Ordinal)
            && long.TryParse(value.AsSpan(6, value.Length - 8), NumberStyles.Integer, CultureInfo.InvariantCulture, out var milliseconds))
            return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime;
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed) ? parsed : null;
    }
}
