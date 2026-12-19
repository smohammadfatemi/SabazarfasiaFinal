using System.Globalization;
using System.Text;
using ClosedXML.Excel;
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
        if (CsvFile is null || CsvFile.Length == 0
            || !new[] { ".csv", ".xlsx" }.Contains(Path.GetExtension(CsvFile.FileName), StringComparer.OrdinalIgnoreCase))
        {
            Error = "فایل CSV خروجی Issabel یا فایل Excel مطابق الگوی نمونه انتخاب کنید.";
            return Page();
        }
        if (CsvFile.Length > 10 * 1024 * 1024)
        {
            Error = "حداکثر حجم فایل ۱۰ مگابایت است.";
            return Page();
        }

        await using var stream = new MemoryStream();
        await CsvFile.CopyToAsync(stream, cancellationToken);
        var uploadedBytes = stream.ToArray();
        byte[] bytes;
        try
        {
            bytes = Path.GetExtension(CsvFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? ConvertCdrExcelToCsv(uploadedBytes)
                : uploadedBytes;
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


    public IActionResult OnGetCdrTemplate()
    {
        if (companyScope.CompanyId is null) return Forbid();
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("CDR");
        var headers = new[] { "date", "source", "destination", "status", "duration", "uniqueid", "recording",
            "src. channel", "dst. channel", "ring group", "cnam", "account code", "cnum", "outbound cnum", "did" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.Column(1).Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
        sheet.Column(6).Style.NumberFormat.Format = "@";
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
        var guide = workbook.Worksheets.Add("راهنما");
        guide.Cell(1, 1).Value = "الگوی ورود تماس‌های Issabel";
        guide.Cell(2, 1).Value = "برای دریافت مستقیم از Issabel، فایل CSV اصلی را بارگذاری کنید؛ نیازی به بازذخیره آن در Excel نیست.";
        guide.Cell(3, 1).Value = "برای ورود از طریق این الگوی Excel، ستون‌های date، source، destination، status، duration و uniqueid الزامی هستند.";
        guide.Cell(4, 1).Value = "تاریخ باید تاریخ/زمان محلی PBX باشد؛ منطقه زمانی Issabel را هنگام تأیید ورود مشخص کنید.";
        guide.Cell(5, 1).Value = "uniqueid را به‌صورت متن نگه دارید تا Excel آن را به عدد علمی تبدیل نکند.";
        guide.Cell(6, 1).Value = "هر ردیف یک CDR است؛ ردیف‌های چندبخشی ادغام نمی‌شوند و شناسه تکراری دوباره وارد نخواهد شد.";
        guide.Column(1).Width = 115;
        guide.Style.Alignment.WrapText = true;
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "SabaWorkPortal-Issabel-CDR-Template.xlsx");
    }

    private static byte[] ConvertCdrExcelToCsv(byte[] content)
    {
        using var input = new MemoryStream(content);
        using var workbook = new XLWorkbook(input);
        var sheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidDataException("فایل Excel فاقد شیت CDR است.");
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        var lastColumn = sheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
        if (lastRow < 2 || lastRow > 50001 || lastColumn < 6 || lastColumn > 30)
            throw new InvalidDataException("ابعاد فایل Excel معتبر نیست؛ حداکثر ۵۰ هزار ردیف و ۳۰ ستون مجاز است.");

        static string Csv(string value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        var builder = new StringBuilder();
        for (var row = 1; row <= lastRow; row++)
        {
            var fields = new string[lastColumn];
            for (var col = 1; col <= lastColumn; col++)
            {
                var cell = sheet.Cell(row, col);
                if (row > 1 && col == 1 && cell.TryGetValue<DateTime>(out var date))
                    fields[col - 1] = date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                else
                    fields[col - 1] = cell.GetString().Trim();
            }
            builder.AppendLine(string.Join(",", fields.Select(Csv)));
        }
        return new UTF8Encoding(true).GetBytes(builder.ToString());
    }

}
