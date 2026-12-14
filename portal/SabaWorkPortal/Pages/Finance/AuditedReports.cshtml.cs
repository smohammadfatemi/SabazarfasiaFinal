using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
[RequestSizeLimit(52_428_800)]
public sealed class AuditedReportsModel(
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    private const long MaxPdfBytes = 50 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    [BindProperty] public int FiscalYear { get; set; } = 1404;
    [BindProperty] public IFormFile? PdfFile { get; set; }
    public IReadOnlyList<ReportRow> Reports { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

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
                if (string.IsNullOrWhiteSpace(extracted)) status = "ScannedNeedsOcr";
                await System.IO.File.WriteAllTextAsync(textPath, extracted, Encoding.UTF8, ct);
            }
            catch
            {
                status = "PdfReadError";
            }

            var row = new ReportRow(id, FiscalYear, Path.GetFileName(file.FileName), file.Length,
                DateTime.UtcNow, sha, pages, extracted.Length, status);
            await System.IO.File.WriteAllTextAsync(metaPath, JsonSerializer.Serialize(row, JsonOptions), Encoding.UTF8, ct);
            Notice = status == "TextExtracted"
                ? "گزارش ذخیره شد و متن قابل استخراج PDF خوانده شد. مرحله بعد، تطبیق سرفصل‌ها و ارقام با دفتر کل است."
                : "فایل اصلی با موفقیت بایگانی شد؛ این PDF اسکن‌شده یا فاقد لایه متن است و برای خواندن ارقام به OCR فارسی نیاز دارد.";
        }
        catch
        {
            foreach (var path in new[] { pdfPath, textPath, metaPath })
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            Error = "ذخیره گزارش با خطا مواجه شد؛ فایل ناقص نگهداری نشد.";
        }

        await LoadReportsAsync(companyId, ct);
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
