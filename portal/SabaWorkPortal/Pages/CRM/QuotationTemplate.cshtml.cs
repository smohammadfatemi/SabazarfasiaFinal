using System.IO.Compression;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class QuotationTemplateModel(PortalDbContext db) : PageModel
{
    private const long MaxTemplateBytes = 5 * 1024 * 1024;
    public bool HasTemplate { get; private set; }
    [BindProperty(SupportsGet = true)] public string TemplateKind { get; set; } = "quotation";
    public string TemplateKindLabel => TemplateKind switch
    {
        "manufacturing-order" => "Ø¯Ø³ØªÙˆØ± Ø³Ø§Ø®Øª",
        "goods-release" => "ØªØ±Ø®ÛŒØµ Ú©Ø§Ù„Ø§",
        _ => "Ù¾ÛŒØ´â€ŒÙØ§Ú©ØªÙˆØ±"
    };
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    private bool IsTemplateAdmin => User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");
    private string TemplateDirectory(int companyId) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SabaWorkPortal", "CrmQuotationTemplates", companyId.ToString());
    private static string NormalizeTemplateKind(string? value) => value switch
    {
        "manufacturing-order" => "manufacturing-order",
        "goods-release" => "goods-release",
        _ => "quotation"
    };
    private string TemplatePath(int companyId, string? kind = null) => Path.Combine(TemplateDirectory(companyId),
        NormalizeTemplateKind(kind ?? TemplateKind) switch
        {
            "manufacturing-order" => "manufacturing-order.docx",
            "goods-release" => "goods-release.docx",
            _ => "active-template.docx"
        });

    public IActionResult OnGetSample()
    {
        if (!IsTemplateAdmin) return Forbid();
        var bytes = SabaWorkPortal.Services.CrmQuotationDocumentService.CreateStarterTemplate();
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "Saba-Quotation-Template-Sample.docx");
    }

    public IActionResult OnGet()
    {
        if (!IsTemplateAdmin) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        TemplateKind = NormalizeTemplateKind(TemplateKind);
        var path = TemplatePath(companyId, TemplateKind);
        EnsureSafeExistingPath(companyId, TemplateKind);
        HasTemplate = System.IO.File.Exists(path);
        return Page();
    }

    public async Task<IActionResult> OnPostUploadAsync(IFormFile? template, CancellationToken ct)
    {
        if (!IsTemplateAdmin) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        TemplateKind = NormalizeTemplateKind(TemplateKind);
        if (template is null || template.Length is <= 0 or > MaxTemplateBytes)
            return BadRequest("ÙØ§ÛŒÙ„ Ù‚Ø§Ù„Ø¨ Ø¨Ø§ÛŒØ¯ DOCX Ùˆ Ø­Ø¯Ø§Ú©Ø«Ø± Ûµ Ù…Ú¯Ø§Ø¨Ø§ÛŒØª Ø¨Ø§Ø´Ø¯.");

        var extension = Path.GetExtension(template.FileName);
        if (!string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("ÙÙ‚Ø· ÙØ§ÛŒÙ„ Word Ø¨Ø§ ÙØ±Ù…Øª DOCX Ù¾Ø°ÛŒØ±ÙØªÙ‡ Ù…ÛŒâ€ŒØ´ÙˆØ¯.");

        // Enforce the limit while reading; do not trust the multipart Content-Length metadata.
        await using var input = template.OpenReadStream();
        using var buffer = new MemoryStream((int)Math.Min(template.Length, MaxTemplateBytes));
        var chunk = new byte[81920];
        long totalBytes = 0;
        while (true)
        {
            var read = await input.ReadAsync(chunk, ct);
            if (read == 0) break;
            totalBytes += read;
            if (totalBytes > MaxTemplateBytes)
                return BadRequest("Ø­Ø¬Ù… ÙØ§ÛŒÙ„ Ù‚Ø§Ù„Ø¨ Ù†Ø¨Ø§ÛŒØ¯ Ø¨ÛŒØ´ØªØ± Ø§Ø² Ûµ Ù…Ú¯Ø§Ø¨Ø§ÛŒØª Ø¨Ø§Ø´Ø¯.");
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }

        var bytes = buffer.ToArray();
        if (!IsValidDocx(bytes)) return BadRequest("Ø³Ø§Ø®ØªØ§Ø± ÙØ§ÛŒÙ„ DOCX Ù…Ø¹ØªØ¨Ø± Ù†ÛŒØ³Øª.");

        EnsureSafeTemplateDirectory(companyId);
        var path = TemplatePath(companyId, TemplateKind);
        EnsureNotReparsePointIfPresent(path);
        var tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await System.IO.File.WriteAllBytesAsync(tempPath, bytes, ct);
            System.IO.File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            if (System.IO.File.Exists(tempPath)) System.IO.File.Delete(tempPath);
        }
        return RedirectToPage(new { kind = TemplateKind });
    }

    public IActionResult OnPostRemoveAsync()
    {
        if (!IsTemplateAdmin) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        TemplateKind = NormalizeTemplateKind(TemplateKind);
        EnsureSafeExistingPath(companyId, TemplateKind);
        var path = TemplatePath(companyId, TemplateKind);
        EnsureNotReparsePointIfPresent(path);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        return RedirectToPage(new { kind = TemplateKind });
    }

    private void EnsureSafeTemplateDirectory(int companyId)
    {
        var current = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SabaWorkPortal");
        EnsureNotReparsePointIfPresent(current);
        foreach (var segment in new[] { "CrmQuotationTemplates", companyId.ToString() })
        {
            current = Path.Combine(current, segment);
            if (!Directory.Exists(current)) Directory.CreateDirectory(current);
            EnsureNotReparsePointIfPresent(current);
        }
    }

    private void EnsureSafeExistingPath(int companyId, string? kind = null)
    {
        var current = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SabaWorkPortal");
        EnsureNotReparsePointIfPresent(current);
        foreach (var segment in new[] { "CrmQuotationTemplates", companyId.ToString() })
        {
            current = Path.Combine(current, segment);
            if (!Directory.Exists(current)) return;
            EnsureNotReparsePointIfPresent(current);
        }
        EnsureNotReparsePointIfPresent(TemplatePath(companyId, kind));
    }
    private static void EnsureNotReparsePointIfPresent(string path)
    {
        try
        {
            if ((System.IO.File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("CRM quotation template storage cannot contain symbolic links or reparse points.");
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }

    private static bool IsValidDocx(byte[] bytes)
    {
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            if (archive.Entries.Count > 1000 ||
                archive.Entries.Sum(x => x.Length) > 25 * 1024 * 1024 ||
                archive.GetEntry("[Content_Types].xml") is null ||
                archive.GetEntry("word/document.xml") is null)
                return false;

            using var documentStream = new MemoryStream(bytes, writable: false);
            using var document = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(documentStream, false);
            return document.MainDocumentPart?.Document is not null;
        }
        catch (Exception ex) when (ex is InvalidDataException or
                                   DocumentFormat.OpenXml.Packaging.OpenXmlPackageException or
                                   System.Xml.XmlException)
        {
            return false;
        }
    }
}