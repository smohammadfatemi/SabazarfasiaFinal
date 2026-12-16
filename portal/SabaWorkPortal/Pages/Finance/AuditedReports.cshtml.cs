using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
[RequestSizeLimit(62_914_560)]
[RequestFormLimits(MultipartBodyLengthLimit = 62_914_560)]
public sealed class AuditedReportsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    private const long MaxPdfBytes = 50 * 1024 * 1024;
    private const long MaxExcelBytes = 25 * 1024 * 1024;
    private const int MinArchivedFiscalYear = 1399;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    [BindProperty(SupportsGet = true)] public int FiscalYear { get; set; } = CurrentFiscalYear();
    [BindProperty] public IFormFile? PdfFile { get; set; }
    [BindProperty] public IFormFile? ExcelFile { get; set; }
    public IReadOnlyList<int> FiscalYears { get; private set; } = [];
    public IReadOnlyList<ReportRow> Reports { get; private set; } = [];
    public IReadOnlyList<ExcelReportRow> ExcelReports { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public int? ReferenceFiscalYear { get; private set; }
    public string? ReferenceOpinion { get; private set; }
    public AuditedFinancialReconciliationResult? Reconciliation { get; private set; }
    public string? ReferenceWarning { get; private set; }
    public IReadOnlyDictionary<string, int> ReferencePages { get; private set; } = new Dictionary<string, int>();
    public string? ReferenceReportId { get; private set; }
    public string? LedgerFromDateQuery { get; private set; }
    public string? LedgerToDateQuery { get; private set; }
    public IReadOnlyDictionary<string, AuditedVarianceResolution> VarianceResolutions { get; private set; } =
        new Dictionary<string, AuditedVarianceResolution>(StringComparer.Ordinal);
    [BindProperty] public string? FigureKey { get; set; }
    [BindProperty] public bool Resolved { get; set; }
    [BindProperty] public string? ResolutionNote { get; set; }
    [BindProperty] public string? ResolutionReference { get; set; }
    public IReadOnlyList<UnmappedStatementAccountRow> UnmappedStatementAccounts { get; private set; } = [];
    public IReadOnlyList<PotentialClosingEntryRow> PotentialClosingEntries { get; private set; } = [];
    public sealed record UnmappedStatementAccountRow(int AccountId, string Code, string Name, string AccountType, decimal Debit, decimal Credit, decimal NetAmount);
    public sealed record PotentialClosingEntryRow(int JournalId, string Number, DateOnly Date, decimal Debit, decimal Credit, decimal NetAmount);


    public sealed record ReportRow(string Id, int FiscalYear, string OriginalFileName, long SizeBytes,
        DateTime UploadedAtUtc, string Sha256, int Pages, int ExtractedCharacters, string ReadStatus);
    public sealed record ExcelReportRow(string Id, int FiscalYear, string OriginalFileName, long SizeBytes,
        DateTime UploadedAtUtc, string Sha256, int Worksheets, int ExtractedCells, int ExtractedCharacters, string ReadStatus);

    private static int CurrentFiscalYear() => new PersianCalendar().GetYear(DateTime.UtcNow);
    private void SetFiscalYears()
    {
        var current = Math.Max(MinArchivedFiscalYear, CurrentFiscalYear());
        FiscalYears = Enumerable.Range(MinArchivedFiscalYear, current - MinArchivedFiscalYear + 1)
            .Reverse().ToArray();
        if (FiscalYear < MinArchivedFiscalYear || FiscalYear > current) FiscalYear = current;
    }

    private string CompanyRoot(int companyId) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "AuditedReports", companyId.ToString());

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        SetFiscalYears();
        await LoadReportsAsync(companyId, ct);
        await LoadReferenceReconciliationAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        if (FiscalYear < MinArchivedFiscalYear || FiscalYear > CurrentFiscalYear()) ModelState.AddModelError(nameof(FiscalYear), "سال مالی باید از ۱۳۹۹ تا سال جاری باشد.");
        if (PdfFile is null || PdfFile.Length == 0) ModelState.AddModelError(nameof(PdfFile), "فایل PDF گزارش حسابرسی را انتخاب کنید.");
        if (PdfFile is { Length: > MaxPdfBytes }) ModelState.AddModelError(nameof(PdfFile), "حداکثر حجم فایل ۵۰ مگابایت است.");
        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            SetFiscalYears();
            await LoadReportsAsync(companyId, ct);
            await LoadReferenceReconciliationAsync(companyId, ct);
            return Page();
        }

        var file = PdfFile!;
        var header = new byte[5];
        await using (var input = file.OpenReadStream())
        {
            var read = await input.ReadAsync(header, ct);
            if (read != 5 || Encoding.ASCII.GetString(header) != "%PDF-")
            {
                Error = "محتوای فایل PDF معتبر نیست.";
                SetFiscalYears();
                await LoadReportsAsync(companyId, ct);
                await LoadReferenceReconciliationAsync(companyId, ct);
                return Page();
            }
        }

        var id = Guid.NewGuid().ToString("N");
        var folder = Path.Combine(CompanyRoot(companyId), FiscalYear.ToString());
        Directory.CreateDirectory(folder);
        var pdfPath = Path.Combine(folder, id + ".pdf");
        var textPath = Path.Combine(folder, id + ".txt");
        var metaPath = Path.Combine(folder, id + ".json");
        try
        {
            await using (var output = new FileStream(pdfPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await file.CopyToAsync(output, ct);

            await using var hashStream = System.IO.File.OpenRead(pdfPath);
            var sha = Convert.ToHexString(await SHA256.HashDataAsync(hashStream, ct));
            var extracted = "";
            var pages = 0;
            var status = "TextExtracted";
            try
            {
                using var document = UglyToad.PdfPig.PdfDocument.Open(pdfPath);
                pages = document.NumberOfPages;
                var builder = new StringBuilder();
                var selectableTextCharacters = 0;
                foreach (var page in document.GetPages())
                {
                    builder.AppendLine($"--- PAGE {page.Number} ---");
                    builder.AppendLine(page.Text);
                    selectableTextCharacters += page.Text.Count(character => !char.IsWhiteSpace(character));
                }

                extracted = builder.ToString();
                // Page labels alone are not extracted document content. Scanned PDFs
                // still produce one "--- PAGE n ---" marker per page, so checking the
                // builder string for whitespace incorrectly skips the OCR fallback.
                // Require a minimum amount of selectable text before trusting PdfPig.
                if (selectableTextCharacters < 80)
                {
                    var ocrText = await ExtractScannedPdfWithOcrAsync(pdfPath, pages, ct);
                    if (!string.IsNullOrWhiteSpace(ocrText))
                    {
                        extracted = ocrText;
                        status = "OcrTextExtracted";
                    }
                    else
                    {
                        status = "ScannedNeedsOcr";
                    }
                }
                await System.IO.File.WriteAllTextAsync(textPath, extracted, Encoding.UTF8, ct);
            }
            catch
            {
                status = "PdfReadError";
            }

            var row = new ReportRow(id, FiscalYear, Path.GetFileName(file.FileName), file.Length,
                DateTime.UtcNow, sha, pages, extracted.Length, status);
            await System.IO.File.WriteAllTextAsync(metaPath, JsonSerializer.Serialize(row, JsonOptions), Encoding.UTF8, ct);
            Notice = status switch
            {
                "TextExtracted" => "گزارش بایگانی شد و متن PDF استخراج شد؛ ارقام پس از تطبیق صفحه و یادداشت قابل اتصال به نسبت‌ها هستند.",
                "OcrTextExtracted" => "گزارش اسکن‌شده بایگانی و با OCR فارسی روی سرور پردازش شد؛ متن استخراجی نیازمند بازبینی ارقام و جدول‌هاست.",
                "ScannedNeedsOcr" => "اصل گزارش بایگانی شد؛ OCR فارسی در دسترس نبود یا متن قابل اتکایی استخراج نشد.",
                _ => "اصل PDF بایگانی شد، اما خواندن ساختار آن با خطا روبه‌رو شد."
            };
        }
        catch
        {
            foreach (var path in new[] { pdfPath, textPath, metaPath })
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            Error = "ذخیره گزارش با خطا مواجه شد؛ فایل ناقص نگهداری نشد.";
        }

        SetFiscalYears();
        await LoadReportsAsync(companyId, ct);
        await LoadReferenceReconciliationAsync(companyId, ct);
        return Page();
    }


    public async Task<IActionResult> OnGetDownloadExcelTemplateAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        SetFiscalYears();
        var bytes = AuditedExcelTemplateService.CreateTemplate(FiscalYear);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Audit-Figures-{FiscalYear}.xlsx");
    }
    public async Task<IActionResult> OnPostUploadExcelAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        if (FiscalYear < MinArchivedFiscalYear || FiscalYear > CurrentFiscalYear())
            ModelState.AddModelError(nameof(FiscalYear), "سال مالی باید از ۱۳۹۹ تا سال جاری باشد.");
        if (ExcelFile is null || ExcelFile.Length == 0)
            ModelState.AddModelError(nameof(ExcelFile), "فایل اکسل حسابرسی یا تراز آزمایشی را انتخاب کنید.");
        if (ExcelFile is { Length: > MaxExcelBytes })
            ModelState.AddModelError(nameof(ExcelFile), "حداکثر حجم فایل Excel برابر ۲۵ مگابایت است.");
        if (ExcelFile is not null && !string.Equals(Path.GetExtension(ExcelFile.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(ExcelFile), "برای امنیت و خواندن مطمئن، فقط فایل .xlsx پذیرفته می‌شود؛ فایل‌های ماکرو دار و قدیمی پذیرفته نیستند.");
        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            SetFiscalYears();
            await LoadReportsAsync(companyId, ct);
            await LoadReferenceReconciliationAsync(companyId, ct);
            return Page();
        }

        var file = ExcelFile!;
        var signature = new byte[2];
        await using (var input = file.OpenReadStream())
        {
            var read = await input.ReadAsync(signature, ct);
            if (read != 2 || signature[0] != 0x50 || signature[1] != 0x4B)
            {
                Error = "ساختار فایل XLSX معتبر نیست.";
                SetFiscalYears();
                await LoadReportsAsync(companyId, ct);
                await LoadReferenceReconciliationAsync(companyId, ct);
                return Page();
            }
        }

        var id = Guid.NewGuid().ToString("N");
        var folder = Path.Combine(CompanyRoot(companyId), FiscalYear.ToString());
        Directory.CreateDirectory(folder);
        var workbookPath = Path.Combine(folder, id + ".xlsx");
        var textPath = Path.Combine(folder, id + ".excel.txt");
        var metaPath = Path.Combine(folder, id + ".excel.json");
        try
        {
            await using (var output = new FileStream(workbookPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await file.CopyToAsync(output, ct);

            await using var hashStream = System.IO.File.OpenRead(workbookPath);
            var sha = Convert.ToHexString(await SHA256.HashDataAsync(hashStream, ct));
            var extracted = new StringBuilder();
            var worksheetCount = 0;
            var cellCount = 0;
            var status = "WorkbookExtracted";
            try
            {
                using var workbook = new XLWorkbook(workbookPath);
                if (workbook.Worksheets.Count > 50) throw new InvalidDataException("Workbook has too many worksheets.");
                worksheetCount = workbook.Worksheets.Count;
                foreach (var sheet in workbook.Worksheets)
                {
                    ct.ThrowIfCancellationRequested();
                    extracted.AppendLine($"--- SHEET: {sheet.Name} ---");
                    var used = sheet.RangeUsed();
                    if (used is null) continue;
                    var rowCount = used.RowCount();
                    var columnCount = used.ColumnCount();
                    if ((long)rowCount * columnCount + cellCount > 200_000)
                        throw new InvalidDataException("Workbook exceeds the 200,000-cell extraction safety limit.");
                    for (var row = 1; row <= rowCount; row++)
                    {
                        var values = new string[columnCount];
                        for (var column = 1; column <= columnCount; column++)
                        {
                            var value = used.Cell(row, column).GetFormattedString();
                            values[column - 1] = value.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
                            if (!string.IsNullOrWhiteSpace(value)) cellCount++;
                        }
                        extracted.AppendLine(string.Join("\t", values));
                    }
                }
                await System.IO.File.WriteAllTextAsync(textPath, extracted.ToString(), Encoding.UTF8, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                status = ex is InvalidDataException ? "WorkbookLimitExceeded" : "WorkbookReadError";
                if (System.IO.File.Exists(textPath)) System.IO.File.Delete(textPath);
                extracted.Clear();
            }

            var workbookRow = new ExcelReportRow(id, FiscalYear, Path.GetFileName(file.FileName), file.Length,
                DateTime.UtcNow, sha, worksheetCount, cellCount, extracted.Length, status);
            await System.IO.File.WriteAllTextAsync(metaPath, JsonSerializer.Serialize(workbookRow, JsonOptions), Encoding.UTF8, ct);
            Notice = status == "WorkbookExtracted"
                ? $"فایل اکسل با موفقیت خوانده شد؛ {worksheetCount:N0} شیت و {cellCount:N0} سلول غیرخالی استخراج شد. اصل فایل و متن استخراجی بایگانی شدند."
                : "اصل فایل اکسل بایگانی شد، اما استخراج کامل انجام نشد؛ محدودیت حجم/تعداد سلول یا ساختار فایل باید بررسی شود.";
        }
        catch
        {
            foreach (var path in new[] { workbookPath, textPath, metaPath })
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            Error = "ذخیره فایل اکسل انجام نشد؛ هیچ نسخه ناقصی در بایگانی باقی نماند.";
        }

        SetFiscalYears();
        await LoadReportsAsync(companyId, ct);
        await LoadReferenceReconciliationAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostSetVarianceStatusAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        if (FiscalYear < MinArchivedFiscalYear || FiscalYear > CurrentFiscalYear()) return BadRequest();

        SetFiscalYears();
        await LoadReportsAsync(companyId, ct);
        await LoadReferenceReconciliationAsync(companyId, ct);

        if (string.IsNullOrWhiteSpace(FigureKey) ||
            !AuditedExcelTemplateService.FigureDefinitions.Any(x => x.Key == FigureKey))
        {
            Error = "سرفصل مغایرت معتبر نیست.";
            return Page();
        }

        var variance = Reconciliation?.Variances.FirstOrDefault(x => x.Key == FigureKey);
        if (variance is null || variance.MatchesExactly)
        {
            Error = "فقط مغایرت باز و قابل بررسی امکان ثبت پیگیری دارد.";
            return Page();
        }

        var note = ResolutionNote?.Trim() ?? "";
        var reference = ResolutionReference?.Trim() ?? "";
        if (Resolved && (string.IsNullOrWhiteSpace(note) || string.IsNullOrWhiteSpace(reference)))
        {
            Error = "برای ثبت رفع مغایرت، شرح اقدام و شماره سند اصلاحی یا شناسه مدرک الزامی است.";
            return Page();
        }
        if (note.Length > 1000 || reference.Length > 200)
        {
            Error = "طول شرح اقدام یا مرجع اصلاح بیش از حد مجاز است.";
            return Page();
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.Identity?.Name ?? "unknown";
        await new AuditedVarianceResolutionService(db).SetAsync(
            companyId, FiscalYear, FigureKey, Resolved, note, reference, userId, ct);

        Notice = Resolved
            ? "وضعیت رفع مغایرت با شرح و مرجع اصلاح ثبت شد؛ اختلاف عددی دفتر کل بدون تغییر باقی مانده است."
            : "مغایرت برای رسیدگی مجدد باز شد.";
        await LoadVarianceResolutionsAsync(companyId, FiscalYear, ct);
        return Page();
    }

    public async Task<IActionResult> OnGetDownloadTextAsync(string id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0 || !Guid.TryParseExact(id, "N", out _)) return NotFound();
        var root = Path.GetFullPath(CompanyRoot(companyId));
        if (!Directory.Exists(root)) return NotFound();
        var file = Directory.GetFiles(root, id + ".txt", SearchOption.AllDirectories).FirstOrDefault();
        if (file is null || !file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return NotFound();
        var metaPath = Path.ChangeExtension(file, ".json");
        if (!System.IO.File.Exists(metaPath)) return NotFound();
        var meta = JsonSerializer.Deserialize<ReportRow>(await System.IO.File.ReadAllTextAsync(metaPath, ct), JsonOptions);
        if (meta is null || meta.Id != id || meta.ExtractedCharacters <= 0) return NotFound();
        var name = Path.GetFileNameWithoutExtension(meta.OriginalFileName) + "-extracted.txt";
        return PhysicalFile(file, "text/plain; charset=utf-8", name);
    }

    public async Task<IActionResult> OnGetDownloadExcelTextAsync(string id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0 || !Guid.TryParseExact(id, "N", out _)) return NotFound();
        var root = Path.GetFullPath(CompanyRoot(companyId));
        if (!Directory.Exists(root)) return NotFound();
        var file = Directory.GetFiles(root, id + ".excel.txt", SearchOption.AllDirectories).FirstOrDefault();
        if (file is null || !file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return NotFound();
        var metaPath = Path.Combine(Path.GetDirectoryName(file)!, id + ".excel.json");
        if (!System.IO.File.Exists(metaPath)) return NotFound();
        var meta = JsonSerializer.Deserialize<ExcelReportRow>(await System.IO.File.ReadAllTextAsync(metaPath, ct), JsonOptions);
        if (meta is null || meta.Id != id || meta.ExtractedCharacters <= 0) return NotFound();
        var name = Path.GetFileNameWithoutExtension(meta.OriginalFileName) + "-extracted.txt";
        return PhysicalFile(file, "text/plain; charset=utf-8", name);
    }
    public async Task<IActionResult> OnGetDownloadExcelAsync(string id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        if (!Guid.TryParseExact(id, "N", out _)) return NotFound();
        var root = Path.GetFullPath(CompanyRoot(companyId));
        if (!Directory.Exists(root)) return NotFound();
        var file = Directory.GetFiles(root, id + ".xlsx", SearchOption.AllDirectories).FirstOrDefault();
        if (file is null || !file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return NotFound();
        var metaPath = Path.Combine(Path.GetDirectoryName(file)!, id + ".excel.json");
        if (!System.IO.File.Exists(metaPath)) return NotFound();
        var meta = JsonSerializer.Deserialize<ExcelReportRow>(await System.IO.File.ReadAllTextAsync(metaPath, ct), JsonOptions);
        if (meta is null || meta.Id != id) return NotFound();
        return PhysicalFile(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", meta.OriginalFileName);
    }

    public async Task<IActionResult> OnGetDownloadAsync(string id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        if (!Guid.TryParseExact(id, "N", out _)) return NotFound();
        var root = Path.GetFullPath(CompanyRoot(companyId));
        if (!Directory.Exists(root)) return NotFound();
        var file = Directory.GetFiles(root, id + ".pdf", SearchOption.AllDirectories).FirstOrDefault();
        if (file is null || !file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return NotFound();
        var metaPath = Path.ChangeExtension(file, ".json");
        if (!System.IO.File.Exists(metaPath)) return NotFound();
        var meta = JsonSerializer.Deserialize<ReportRow>(await System.IO.File.ReadAllTextAsync(metaPath, ct), JsonOptions);
        if (meta is null || meta.Id != id) return NotFound();
        return PhysicalFile(file, "application/pdf", meta.OriginalFileName);
    }

    private static async Task<string> ExtractScannedPdfWithOcrAsync(string pdfPath, int pages, CancellationToken ct)
    {
        const string poppler = @"C:\Program Files\SabaWorkPortal\Tools\Poppler\Library\bin\pdftoppm.exe";
        const string tesseract = @"C:\Program Files\Tesseract-OCR\tesseract.exe";
        if (pages is < 1 or > 80 || !System.IO.File.Exists(poppler) || !System.IO.File.Exists(tesseract))
            return string.Empty;

        var temp = Path.Combine(Path.GetTempPath(), "SabaAuditOcr", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        try
        {
            var prefix = Path.Combine(temp, "page");
            await RunOcrProcessAsync(poppler,
                ["-r", "180", "-png", "-f", "1", "-l", pages.ToString(), pdfPath, prefix], timeout.Token);

            var images = Directory.GetFiles(temp, "page-*.png")
                .OrderBy(path =>
                {
                    var suffix = Path.GetFileNameWithoutExtension(path).Split('-').Last();
                    return int.TryParse(suffix, out var number) ? number : int.MaxValue;
                }).ToArray();
            if (images.Length == 0) return string.Empty;

            var result = new StringBuilder();
            foreach (var image in images)
            {
                timeout.Token.ThrowIfCancellationRequested();
                var pageName = Path.GetFileNameWithoutExtension(image);
                var pageNumberText = pageName.Split('-').Last();
                var pageNumber = int.TryParse(pageNumberText, out var number) ? number : 0;
                var text = await RunOcrProcessAsync(tesseract,
                    [image, "stdout", "-l", "fas+eng", "--psm", "6"], timeout.Token);
                result.AppendLine($"--- OCR PAGE {pageNumber} ---");
                result.AppendLine(text);
            }
            return result.ToString();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return string.Empty;
        }
        finally
        {
            try { if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true); }
            catch { /* Temporary OCR images are best-effort cleanup. */ }
        }
    }

    private static async Task<string> RunOcrProcessAsync(string executable, IReadOnlyList<string> arguments, CancellationToken ct)
    {
        var start = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = start };
        if (!process.Start()) throw new InvalidOperationException("OCR process could not start.");
        var outputTask = process.StandardOutput.ReadToEndAsync(ct);
        var errorTask = process.StandardError.ReadToEndAsync(ct);
        try { await process.WaitForExitAsync(ct); }
        catch
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            throw;
        }
        var output = await outputTask;
        var error = await errorTask;
        if (process.ExitCode != 0) throw new InvalidOperationException($"OCR process failed: {error}");
        return output;
    }


    private async Task LoadReferenceReconciliationAsync(int companyId, CancellationToken ct)
    {
        ReferenceReportId = null;
        LedgerFromDateQuery = null;
        LedgerToDateQuery = null;
        VarianceResolutions = new Dictionary<string, AuditedVarianceResolution>(StringComparer.Ordinal);
        var path = Path.Combine(CompanyRoot(companyId), FiscalYear.ToString(), "reference", "audit-reference.json");
        if (!System.IO.File.Exists(path)) return;

        try
        {
            using var document = JsonDocument.Parse(await System.IO.File.ReadAllTextAsync(path, ct));
            var root = document.RootElement;
            var figures = root.GetProperty("auditedFigures");
            decimal Amount(string key) => decimal.Parse(
                figures.GetProperty(key).GetString() ?? "0",
                NumberStyles.Number,
                CultureInfo.InvariantCulture);

            var audited = new AuditedFinancialFigureSet(
                Amount("totalAssets"),
                Amount("nonCurrentAssets"),
                Amount("currentAssets"),
                Amount("totalLiabilities"),
                Amount("currentLiabilities"),
                Amount("totalEquity"),
                Amount("netSales"),
                Amount("costOfGoodsSold"),
                Amount("grossProfit"),
                Amount("operatingProfit"),
                Amount("netProfit"));

            var pages = new Dictionary<string, int>(StringComparer.Ordinal);
            if (root.TryGetProperty("evidence", out var evidence) && evidence.ValueKind == JsonValueKind.Object)
            {
                foreach (var item in evidence.EnumerateObject())
                    if (item.Value.TryGetProperty("page", out var pageValue) && pageValue.TryGetInt32(out var pageNumber) && pageNumber > 0)
                        pages[item.Name] = pageNumber;
            }

            // Older reference files store statement-level page numbers under source.statementPages
            // rather than per-figure evidence. Expand those audited statement references so each
            // of the 11 figures has a visible, traceable source page in the reconciliation table.
            if (root.TryGetProperty("source", out var sourceElement) &&
                sourceElement.TryGetProperty("statementPages", out var statementPages) &&
                statementPages.TryGetProperty("incomeStatement", out var incomePageElement) &&
                incomePageElement.TryGetInt32(out var incomePage) &&
                statementPages.TryGetProperty("balanceSheet", out var balancePageElement) &&
                balancePageElement.TryGetInt32(out var balancePage))
            {
                foreach (var item in AuditedFinancialReconciliation.MapStatementPages(incomePage, balancePage))
                    pages.TryAdd(item.Key, item.Value);
            }
            ReferencePages = pages;

            var year = root.GetProperty("fiscalYear").GetInt32();
            ReferenceFiscalYear = year;
            if (root.TryGetProperty("source", out var sourceForDocument) &&
                sourceForDocument.TryGetProperty("documentSha256", out var sourceHashElement))
            {
                var sourceHash = sourceHashElement.GetString();
                if (!string.IsNullOrWhiteSpace(sourceHash))
                    ReferenceReportId = Reports.FirstOrDefault(report => report.FiscalYear == year &&
                        string.Equals(report.Sha256, sourceHash, StringComparison.OrdinalIgnoreCase))?.Id;
            }

            var linkCalendar = new PersianCalendar();
            var ledgerFrom = DateOnly.FromDateTime(linkCalendar.ToDateTime(year, 1, 1, 0, 0, 0, 0));
            var ledgerTo = DateOnly.FromDateTime(linkCalendar.ToDateTime(year + 1, 1, 1, 0, 0, 0, 0).AddDays(-1));
            LedgerFromDateQuery = ledgerFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            LedgerToDateQuery = ledgerTo.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var hasUploadedPdf = Reports.Any(report => report.FiscalYear == year);
            if (!hasUploadedPdf || ReferencePages.Count < 11)
            {
                ReferenceWarning = "مرجع ارقام حسابرسی بدون PDF و شماره صفحه برای تمام 11 قلم اصلی تأیید نشده است؛ مقادیر فعلی مرجع اولیه هستند و نباید قطعی تلقی شوند.";
            }

            var ledger = await AuditedReportLedgerSnapshotService.GetAsync(db, companyId, year, ct);
            if (ledger is null)
            {
                var ledgerWarning = "دفتر کل برای این سال قابل محاسبه نیست یا داده پس‌شتده کافی ندارد.";
                ReferenceWarning = string.IsNullOrWhiteSpace(ReferenceWarning) ? ledgerWarning : ReferenceWarning + " " + ledgerWarning;
                return;
            }

            ReferenceOpinion = root.GetProperty("source").GetProperty("opinion").GetString();
            Reconciliation = AuditedFinancialReconciliation.Compare(audited, ledger);
            await LoadVarianceResolutionsAsync(companyId, year, ct);

            // Read-only diagnostic: surface active-period posting accounts that have activity
            // but no analytical mapping, instead of silently omitting them from ratio calculations.
            var calendar = new PersianCalendar();
            var fromDate = DateOnly.FromDateTime(calendar.ToDateTime(year, 1, 1, 0, 0, 0, 0));
            var toDate = DateOnly.FromDateTime(calendar.ToDateTime(year + 1, 1, 1, 0, 0, 0, 0).AddDays(-1));
            var mappedIds = (await db.FinanceAccountAnalysisMappings.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.EffectiveFrom <= toDate &&
                    (x.EffectiveTo == null || x.EffectiveTo >= fromDate))
                .Select(x => x.AccountId).Distinct().ToListAsync(ct)).ToHashSet();
            var activeMovements = await (
                from line in db.FinanceJournalLines.AsNoTracking()
                join journal in db.FinanceJournals.AsNoTracking()
                    on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
                join account in db.FinanceAccounts.AsNoTracking()
                    on new { line.CompanyId, AccountId = line.AccountId } equals new { account.CompanyId, AccountId = account.Id }
                where line.CompanyId == companyId && journal.CompanyId == companyId && account.CompanyId == companyId
                    && journal.Status == FinanceJournalStatus.Posted
                    && journal.JournalDate >= fromDate && journal.JournalDate <= toDate
                    && account.IsPosting
                    && (account.AccountType == FinanceAccountType.Revenue ||
                        account.AccountType == FinanceAccountType.Expense ||
                        account.AccountType == FinanceAccountType.CostOfSales ||
                        account.AccountType == FinanceAccountType.Equity)
                group new { account.Id, account.Code, account.Name, account.AccountType, line.Debit, line.Credit, account.Nature }
                    by new { account.Id, account.Code, account.Name, account.AccountType, account.Nature } into g
                select new
                {
                    g.Key.Id, g.Key.Code, g.Key.Name, g.Key.AccountType, g.Key.Nature,
                    Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit)
                }).ToListAsync(ct);
            UnmappedStatementAccounts = activeMovements
                .Where(x => !mappedIds.Contains(x.Id) && (x.Debit != 0m || x.Credit != 0m))
                .Select(x => new UnmappedStatementAccountRow(
                    x.Id, x.Code, x.Name, x.AccountType.ToString(), x.Debit, x.Credit,
                    x.Nature == FinanceAccountNature.Debit ? x.Debit - x.Credit : x.Credit - x.Debit))
                .OrderByDescending(x => Math.Abs(x.NetAmount)).Take(50).ToArray();

            // Potential closing/retained-earnings transfers are flagged for human review only.
            // They are deliberately NOT excluded from the ledger automatically.
            var retainedEarningsId = await db.FinanceAccounts.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.Code == "315")
                .Select(x => (int?)x.Id).FirstOrDefaultAsync(ct);
            if (retainedEarningsId.HasValue)
            {
                var candidates = await (
                    from line in db.FinanceJournalLines.AsNoTracking()
                    join journal in db.FinanceJournals.AsNoTracking()
                        on new { line.CompanyId, line.JournalId } equals new { journal.CompanyId, JournalId = journal.Id }
                    where line.CompanyId == companyId && journal.CompanyId == companyId
                        && line.AccountId == retainedEarningsId.Value
                        && journal.Status == FinanceJournalStatus.Posted
                        && journal.JournalDate >= fromDate && journal.JournalDate <= toDate
                        && (line.Description ?? "").Contains("بستن حساب")
                    group new { journal.Id, journal.Number, journal.JournalDate, line.Debit, line.Credit }
                        by new { journal.Id, journal.Number, journal.JournalDate } into g
                    select new
                    {
                        g.Key.Id, g.Key.Number, g.Key.JournalDate,
                        Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit)
                    }).ToListAsync(ct);
                PotentialClosingEntries = candidates
                    .Where(x => Math.Abs(x.Debit - x.Credit) >= 1_000_000_000m)
                    .OrderByDescending(x => Math.Abs(x.Debit - x.Credit))
                    .Select(x => new PotentialClosingEntryRow(x.Id, x.Number, x.JournalDate, x.Debit, x.Credit, x.Debit - x.Credit))
                    .Take(20).ToArray();
            }
        }
        catch
        {
            ReferenceWarning = "خواندن مرجع حسابرسی یا محاسبه تطبیق با دفتر کل با خطا مواجه شد؛ فایل مرجع بدون تغییر باقی مانده است.";
        }
    }

    private async Task LoadVarianceResolutionsAsync(int companyId, int fiscalYear, CancellationToken ct)
    {
        VarianceResolutions = await new AuditedVarianceResolutionService(db)
            .GetLatestForYearAsync(companyId, fiscalYear, ct);
    }

    public string FormatPersianDate(DateOnly date)
    {
        var calendar = new PersianCalendar();
        var value = date.ToDateTime(TimeOnly.MinValue);
        var culture = CultureInfo.GetCultureInfo("fa-IR");
        return $"{calendar.GetYear(value).ToString("0000", culture)}/{calendar.GetMonth(value).ToString("00", culture)}/{calendar.GetDayOfMonth(value).ToString("00", culture)}";
    }

    private async Task LoadReportsAsync(int companyId, CancellationToken ct)
    {
        SetFiscalYears();
        var root = CompanyRoot(companyId);
        if (!Directory.Exists(root)) { Reports = []; ExcelReports = []; return; }
        var rows = new List<ReportRow>();
        foreach (var path in Directory.GetFiles(root, "*.json", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var row = JsonSerializer.Deserialize<ReportRow>(await System.IO.File.ReadAllTextAsync(path, ct), JsonOptions);
                if (row is not null && System.IO.File.Exists(Path.ChangeExtension(path, ".pdf"))) rows.Add(row);
            }
            catch { /* A damaged sidecar is omitted; original PDFs are preserved. */ }
        }
        Reports = rows.OrderByDescending(x => x.FiscalYear).ThenByDescending(x => x.UploadedAtUtc).ToArray();
        await LoadExcelReportsAsync(companyId, ct);
    }

    private async Task LoadExcelReportsAsync(int companyId, CancellationToken ct)
    {
        var root = CompanyRoot(companyId);
        if (!Directory.Exists(root)) { ExcelReports = []; return; }
        var rows = new List<ExcelReportRow>();
        foreach (var path in Directory.GetFiles(root, "*.excel.json", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var row = JsonSerializer.Deserialize<ExcelReportRow>(await System.IO.File.ReadAllTextAsync(path, ct), JsonOptions);
                if (row is not null && System.IO.File.Exists(Path.Combine(Path.GetDirectoryName(path)!, row.Id + ".xlsx")))
                    rows.Add(row);
            }
            catch { /* Preserve original workbooks even if a sidecar is damaged. */ }
        }
        ExcelReports = rows.OrderByDescending(x => x.FiscalYear).ThenByDescending(x => x.UploadedAtUtc).ToArray();
    }
}
