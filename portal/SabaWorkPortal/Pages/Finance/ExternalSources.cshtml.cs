using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class ExternalSourcesModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions,
    ExternalFinanceSourceReader reader) : PageModel
{
    public sealed record SourceOption(
        int Id, string Name, CompanyIntegrationKind Kind, string Host, int Port, string? DatabaseName,
        bool IsEnabled, DateTime? LastReadAtUtc, bool? LastReadSucceeded, int LastReadRowCount, string? LastReadSummary);

    public IReadOnlyList<SourceOption> Sources { get; private set; } = [];
    public ExternalFinanceReadResult? ReadResult { get; private set; }
    public int? SelectedSourceId { get; private set; }
    public string? Notice { get; private set; }
    public string? ErrorMessage { get; private set; }

    private async Task<bool> CanReadAsync(CancellationToken ct)
        => await menuPermissions.CanAccessAsync(User, "Finance", ct);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await CanReadAsync(ct)) return Forbid();
        await LoadSourcesAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostReadAsync(int id, int? fiscalPeriodId, CancellationToken ct)
    {
        if (!await CanReadAsync(ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        SelectedSourceId = id;
        var source = await db.CompanyIntegrationConnections.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == id && x.IsEnabled &&
            (x.Kind == CompanyIntegrationKind.SqlServerReadOnly || x.Kind == CompanyIntegrationKind.RestApi), ct);
        if (source is null) return NotFound();

        source.LastReadAtUtc = DateTime.UtcNow;
        source.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            ReadResult = await reader.ReadAsync(source, fiscalPeriodId, ct);
            source.LastReadSucceeded = true;
            source.LastReadRowCount = ReadResult.RowCount;
            source.LastReadHash = ReadResult.Sha256;
            var documents = ReadResult.Periods.Sum(x => x.DocumentCount);
            var lines = ReadResult.Periods.Sum(x => x.LineCount);
            var trialBalanceSummary = ReadResult.TrialBalanceFiscalPeriodId.HasValue
                ? $"، تراز آزمایشی دوره انتخابی: {ReadResult.TrialBalance.Count:N0} حساب"
                : string.Empty;
            source.LastReadSummary = $"{ReadResult.Periods.Count} دوره مالی، {documents:N0} سند، {lines:N0} ردیف{trialBalanceSummary}؛ فقط خواندن";
            Notice = "خواندن مستقیم منبع موفق بود. هیچ دستور ثبت، ویرایش یا حذف به سیستم مالی مبدأ ارسال نشده است.";
        }
        catch (Exception exception)
        {
            source.LastReadSucceeded = false;
            source.LastReadSummary = exception.GetBaseException().Message;
            if (source.LastReadSummary.Length > 600) source.LastReadSummary = source.LastReadSummary[..600];
            ErrorMessage = "خواندن منبع مالی انجام نشد: " + source.LastReadSummary;
        }

        await db.SaveChangesAsync(ct);
        await LoadSourcesAsync(ct);
        return Page();
    }

    private async Task LoadSourcesAsync(CancellationToken ct)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return;
        Sources = await db.CompanyIntegrationConnections.AsNoTracking()
            .Where(x => x.CompanyId == companyId &&
                (x.Kind == CompanyIntegrationKind.SqlServerReadOnly || x.Kind == CompanyIntegrationKind.RestApi))
            .OrderBy(x => x.Name)
            .Select(x => new SourceOption(x.Id, x.Name, x.Kind, x.Host, x.Port, x.DatabaseName,
                x.IsEnabled, x.LastReadAtUtc, x.LastReadSucceeded, x.LastReadRowCount, x.LastReadSummary))
            .ToListAsync(ct);
    }
}