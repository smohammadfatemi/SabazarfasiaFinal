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
public sealed class TadbirModel(
    PortalDbContext db,
    MenuPermissionService menuPermissions,
    TadbirFinanceReadService liveTadbir) : PageModel
{
    public FinanceTadbirImportBatch? LatestBatch { get; private set; }
    public IReadOnlyList<TableCount> TableCounts { get; private set; } = [];
    public int JournalCount { get; private set; }
    public int JournalLineCount { get; private set; }
    public string? StatusMessage { get; private set; }
    public TadbirConnectorStatus? LiveConnection { get; private set; }
    public TadbirFinanceOverview? LiveOverview { get; private set; }
    public string? LiveError { get; private set; }
    public sealed record TableCount(string TableName, int Count);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        LiveConnection = await liveTadbir.GetStatusAsync(ct);
        if (LiveConnection.IsEnabled && LiveConnection.LastTestSucceeded == true)
        {
            try { LiveOverview = await liveTadbir.GetOverviewAsync(ct); }
            catch { LiveError = "اتصال زنده برقرار نشد یا کنترل امنیتی مجوزها ناموفق بود؛ آرشیو تاریخی پورتال بدون تغییر در دسترس است."; }
        }
        LatestBatch = await db.FinanceTadbirImportBatches.AsNoTracking()
            .Where(x => x.Status == "Completed" && x.IsReadOnlyArchive).OrderByDescending(x => x.ImportedAtUtc).FirstOrDefaultAsync(ct);
        if (LatestBatch is null)
        {
            StatusMessage = "هنوز نسخه مستقلی از اطلاعات مالی مرجع در پورتال ثبت نشده است.";
            return Page();
        }

        var groupedCounts = await db.FinanceTadbirImportRows.AsNoTracking()
            .Where(x => x.BatchId == LatestBatch.Id)
            .GroupBy(x => x.SourceTable)
            .Select(g => new { TableName = g.Key, Count = g.Count() })
            .OrderBy(x => x.TableName)
            .ToListAsync(ct);
        // Materialize the translated aggregate first; record construction stays client-side.
        var counts = groupedCounts.Select(x => new TableCount(x.TableName, x.Count)).ToList();
        // Tadbir stores one empty sentinel row in each of these tables; exclude it from user-facing totals.
        TableCounts = counts.Select(x => x.TableName is "__Transaction__" or "__Article__"
                ? x with { Count = Math.Max(0, x.Count - 1) }
                : x)
            .ToList();
        JournalCount = TableCounts.Where(x => x.TableName == "__Transaction__").Sum(x => x.Count);
        JournalLineCount = TableCounts.Where(x => x.TableName == "__Article__").Sum(x => x.Count);
        return Page();
    }
}
