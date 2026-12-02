using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.CRM;

[Authorize(Roles = "SuperAdmin,CompanyAdmin")]
[RequestSizeLimit(10 * 1024 * 1024)]
public sealed class ImportCallsModel(
    IssabelCdrCsvParser parser,
    IssabelCdrPreviewStore previewStore,
    ICompanyScope companyScope,
    PortalDbContext db) : PageModel
{
    [BindProperty] public IFormFile? CsvFile { get; set; }
    [BindProperty] public string? PreviewToken { get; set; }
    [BindProperty] public string TimeZoneId { get; set; } = "";
    public IssabelCdrCsvParser.ParseResult? Preview { get; private set; }
    public string? Error { get; private set; }
    public string? Success { get; private set; }

    public IActionResult OnGet()
    {
        if (companyScope.CompanyId is null) return Forbid();
        return Page();
    }

    public async Task<IActionResult> OnPostPreviewAsync(CancellationToken cancellationToken)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        if (CsvFile is null || CsvFile.Length == 0 || !Path.GetExtension(CsvFile.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            Error = "یک فایل CSV معتبر انتخاب کنید.";
            return Page();
        }
        if (CsvFile.Length > 10 * 1024 * 1024)
        {
            Error = "حداکثر حجم فایل ۱۰ مگابایت است.";
            return Page();
        }

        await using var stream = new MemoryStream();
        await CsvFile.CopyToAsync(stream, cancellationToken);
        var bytes = stream.ToArray();
        try
        {
            Preview = parser.Parse(bytes);
            if (Preview.Rows.Count == 0)
            {
                Error = "هیچ ردیف قابل ورودی در فایل پیدا نشد.";
                return Page();
            }
            PreviewToken = previewStore.Save(companyId, bytes);
        }
        catch (InvalidDataException ex)
        {
            Error = ex.Message;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostImportAsync(CancellationToken cancellationToken)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        TimeZoneInfo timeZone;
        try
        {
            if (string.IsNullOrWhiteSpace(TimeZoneId))
                throw new TimeZoneNotFoundException("منطقه زمانی سرور Issabel را مشخص کنید؛ برای نمونه Asia/Tehran.");
            timeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId.Trim());
        }
        catch (TimeZoneNotFoundException ex)
        {
            Error = ex.Message;
            return Page();
        }
        catch (InvalidTimeZoneException)
        {
            Error = "شناسه منطقه زمانی معتبر نیست.";
            return Page();
        }

        if (string.IsNullOrWhiteSpace(PreviewToken) || !previewStore.TryTake(companyId, PreviewToken, out var bytes))
        {
            Error = "پیش‌نمایش منقضی شده یا معتبر نیست. فایل را دوباره انتخاب و بررسی کنید.";
            return Page();
        }

        IssabelCdrCsvParser.ParseResult parsed;
        try { parsed = parser.Parse(bytes); }
        catch (InvalidDataException ex) { Error = ex.Message; return Page(); }

        var ids = parsed.Rows.Select(x => x.UniqueId).Distinct(StringComparer.Ordinal).ToArray();
        var existing = new HashSet<string>(StringComparer.Ordinal);
        foreach (var batch in ids.Chunk(500))
        {
            var found = await db.VoipCalls.AsNoTracking()
                .Where(x => x.Provider == "issabel-asterisk" && batch.Contains(x.ExternalCallId))
                .Select(x => x.ExternalCallId)
                .ToListAsync(cancellationToken);
            existing.UnionWith(found);
        }

        var customers = await db.CrmCustomers.AsNoTracking()
            .Select(x => new { x.Id, x.Phone })
            .ToListAsync(cancellationToken);
        var phoneOwners = customers
            .SelectMany(x => new[] { (Phone: IssabelCdrCsvParser.NormalizePhone(x.Phone), x.Id) })
            .Where(x => x.Phone.Length > 0)
            .GroupBy(x => x.Phone, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).Distinct().ToArray(), StringComparer.Ordinal);

        var calls = new List<VoipCall>();
        var invalidDates = 0;
        var unmatched = 0;
        foreach (var row in parsed.Rows)
        {
            if (existing.Contains(row.UniqueId)) continue;
            if (!DateTime.TryParse(row.DateRaw, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var localStarted))
            {
                invalidDates++;
                continue;
            }

            DateTime startedUtc;
            try
            {
                var unspecified = DateTime.SpecifyKind(localStarted, DateTimeKind.Unspecified);
                startedUtc = TimeZoneInfo.ConvertTimeToUtc(unspecified, timeZone);
            }
            catch (ArgumentException)
            {
                invalidDates++;
                continue;
            }

            var matches = new HashSet<int>();
            // Internal extension-to-extension calls must never be attached to a customer.
            // Also ignore short numbers so an extension cannot collide with a customer phone.
            if (row.Direction != "internal")
            {
                if (row.CallerNormalized.Length >= 7 &&
                    phoneOwners.TryGetValue(row.CallerNormalized, out var callerMatches))
                    matches.UnionWith(callerMatches);
                if (row.CalledNormalized.Length >= 7 &&
                    phoneOwners.TryGetValue(row.CalledNormalized, out var calledMatches))
                    matches.UnionWith(calledMatches);
            }
            int? customerId = matches.Count == 1 ? matches.Single() : null;
            if (customerId is null) unmatched++;

            var duration = row.DurationSeconds ?? 0;
            calls.Add(new VoipCall
            {
                CompanyId = companyId,
                Provider = "issabel-asterisk",
                ExternalCallId = row.UniqueId,
                CustomerId = customerId,
                CallerNumber = row.Source,
                CallerNumberNormalized = row.CallerNormalized.Length <= 32 ? row.CallerNormalized : "",
                CalledNumber = row.Destination,
                CalledNumberNormalized = row.CalledNormalized.Length <= 32 ? row.CalledNormalized : "",
                Extension = row.Extension,
                Direction = row.Direction,
                Disposition = string.IsNullOrWhiteSpace(row.Status) || row.Status.Trim().Length > 32 ? "unknown" : row.Status.Trim().ToUpperInvariant(),
                StartedAtUtc = startedUtc,
                DurationSeconds = duration,
                EndedAtUtc = duration > 0 ? startedUtc.AddSeconds(duration) : null,
                RecordingReference = string.IsNullOrWhiteSpace(row.Recording) ? null : Path.GetFileName(row.Recording.Replace('\\', '/')),
                ImportedAtUtc = DateTime.UtcNow
            });
        }

        if (calls.Count == 0)
        {
            Success = $"تماس جدیدی برای ورود پیدا نشد. تکراری: {existing.Count}، تاریخ نامعتبر: {invalidDates}.";
            return Page();
        }

        Preview = parsed;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.VoipCalls.AddRange(calls);
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "unknown",
            ActionKey = "crm.voip.cdr.imported",
            Description = $"ورود {calls.Count} رکورد CDR از فایل CSV؛ تکراری: {existing.Count}؛ تاریخ نامعتبر: {invalidDates}؛ بدون تطبیق یکتای مشتری: {unmatched}.",
            EntityType = "VoipCallImport",
            EntityId = calls.Count.ToString(CultureInfo.InvariantCulture),
            OccurredAt = DateTime.UtcNow
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            Error = "ثبت گروهی انجام نشد؛ ممکن است همین تماس‌ها هم‌زمان در ورود دیگری ثبت شده باشند یا محدودیت پایگاه داده مانع ذخیره شده باشد. هیچ بخشی از این بسته ثبت نشد؛ فایل را دوباره پیش‌نمایش و سپس تلاش کنید.";
            return Page();
        }

        Success = $"ورود انجام شد: {calls.Count} رکورد تماس؛ تکراری قبلی: {existing.Count}؛ تاریخ نامعتبر: {invalidDates}؛ تماس‌های بدون مشتری یکتا: {unmatched}.";
        return Page();
    }
}
