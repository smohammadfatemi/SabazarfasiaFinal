using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
[RequestSizeLimit(52_428_800)]
public sealed class AuditedReportsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    private const long MaxPdfBytes = 50 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    [BindProperty(SupportsGet = true)] public int FiscalYear { get; set; } = 1404;
    [BindProperty] public IFormFile? PdfFile { get; set; }
    public IReadOnlyList<ReportRow> Reports { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public int? ReferenceFiscalYear { get; private set; }
    public string? ReferenceOpinion { get; private set; }
    public AuditedFinancialReconciliationResult? Reconciliation { get; private set; }
    public string? ReferenceWarning { get; private set; }
    public IReadOnlyDictionary<string, int> ReferencePages { get; private set; } = new Dictionary<string, int>();

    public sealed record ReportRow(string Id, int FiscalYear, string OriginalFileName, long SizeBytes,
        DateTime UploadedAtUtc, string Sha256, int Pages, int ExtractedCharacters, string ReadStatus);

    private string CompanyRoot(int companyId) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "AuditedReports", companyId.ToString());

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        await LoadReportsAsync(companyId, ct);
        await LoadReferenceReconciliationAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        if (FiscalYear is < 1300 or > 1500) ModelState.AddModelError(nameof(FiscalYear), "سال مالی شمسی معتبر نیست.");
        if (PdfFile is null || PdfFile.Length == 0) ModelState.AddModelError(nameof(PdfFile), "فایل PDF گزارش حسابرسی را انتخاب کنید.");
        if (PdfFile is { Length: > MaxPdfBytes }) ModelState.AddModelError(nameof(PdfFile), "حداکثر حجم فایل ۵۰ مگابایت است.");
        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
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
                foreach (var page in document.GetPages())
                {
                    builder.AppendLine($"--- PAGE {page.Number} ---");
                    builder.AppendLine(page.Text);
                }
                extracted = builder.ToString();
                if (string.IsNullOrWhiteSpace(extracted))
                {
                    extracted = await ExtractScannedPdfWithOcrAsync(pdfPath, pages, ct);
                    status = string.IsNullOrWhiteSpace(extracted) ? "ScannedNeedsOcr" : "OcrTextExtracted";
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

        await LoadReportsAsync(companyId, ct);
        await LoadReferenceReconciliationAsync(companyId, ct);
        return Page();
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

            if (root.TryGetProperty("evidence", out var evidence) && evidence.ValueKind == JsonValueKind.Object)
            {
                var pages = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var item in evidence.EnumerateObject())
                    if (item.Value.TryGetProperty("page", out var pageValue) && pageValue.TryGetInt32(out var pageNumber) && pageNumber > 0)
                        pages[item.Name] = pageNumber;
                ReferencePages = pages;
            }

            var year = root.GetProperty("fiscalYear").GetInt32();
            ReferenceFiscalYear = year;
            var hasUploadedPdf = Reports.Any(report => report.FiscalYear == year);
            if (!hasUploadedPdf || ReferencePages.Count < 11)
            {
                ReferenceWarning = "\u0645\u0631\u062c\u0639 \u0627\u0631\u0642\u0627\u0645 \u062d\u0633\u0627\u0628\u0631\u0633\u06cc \u0628\u062f\u0648\u0646 PDF \u0648 \u0634\u0645\u0627\u0631\u0647 \u0635\u0641\u062d\u0647 \u0628\u0631\u0627\u06cc \u062a\u0645\u0627\u0645 11 \u0642\u0644\u0645 \u0627\u0635\u0644\u06cc \u062a\u0623\u06cc\u06cc\u062f \u0646\u0634\u062f\u0647 \u0627\u0633\u062a\u061b \u0645\u0642\u0627\u062f\u06cc\u0631 \u0641\u0639\u0644\u06cc \u0645\u0631\u062c\u0639 \u0627\u0648\u0644\u06cc\u0647 \u0647\u0633\u062a\u0646\u062f \u0648 \u0646\u0628\u0627\u06cc\u062f \u0642\u0637\u0639\u06cc \u062a\u0644\u0642\u06cc \u0634\u0648\u0646\u062f.";
            }
            var ledger = await AuditedReportLedgerSnapshotService.GetAsync(db, companyId, year, ct);
            if (ledger is null)
            {
                var ledgerWarning = "\u062f\u0641\u062a\u0631 \u06a9\u0644 \u0628\u0631\u0627\u06cc \u0627\u06cc\u0646 \u0633\u0627\u0644 \u0642\u0627\u0628\u0644 \u0645\u062d\u0627\u0633\u0628\u0647 \u0646\u06cc\u0633\u062a \u06cc\u0627 \u062f\u0627\u062f\u0647 \u067e\u0633\u062a\u200c\u0634\u062f\u0647 \u06a9\u0627\u0641\u06cc \u0646\u062f\u0627\u0631\u062f.";
                ReferenceWarning = string.IsNullOrWhiteSpace(ReferenceWarning) ? ledgerWarning : ReferenceWarning + " " + ledgerWarning;
                return;
            }

            ReferenceFiscalYear = year;
            ReferenceOpinion = root.GetProperty("source").GetProperty("opinion").GetString();
            Reconciliation = AuditedFinancialReconciliation.Compare(audited, ledger);
        }
        catch
        {
            ReferenceWarning = "خواندن مرجع حسابرسی یا محاسبه تطبیق با دفتر کل با خطا مواجه شد؛ فایل مرجع بدون تغییر باقی مانده است.";
        }
    }

    private async Task LoadReportsAsync(int companyId, CancellationToken ct)
    {
        var root = CompanyRoot(companyId);
        if (!Directory.Exists(root)) { Reports = []; return; }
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
    }
}
