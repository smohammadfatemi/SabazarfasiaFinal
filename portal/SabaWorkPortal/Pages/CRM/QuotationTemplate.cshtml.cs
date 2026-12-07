using System.IO.Compression;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class QuotationTemplateModel(PortalDbContext db, IWebHostEnvironment environment) : PageModel
{
    private const long MaxTemplateBytes = 5 * 1024 * 1024;
    public bool HasTemplate { get; private set; }
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    private bool IsTemplateAdmin => User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");
    private string TemplatePath(int companyId) => Path.Combine(environment.ContentRootPath,
        "App_Data", "CrmQuotationTemplates", companyId.ToString(), "active-template.docx");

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
        HasTemplate = System.IO.File.Exists(TemplatePath(companyId));
        return Page();
    }

    public async Task<IActionResult> OnPostUploadAsync(IFormFile? template, CancellationToken ct)
    {
        if (!IsTemplateAdmin) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        if (template is null || template.Length is <= 0 or > MaxTemplateBytes)
            return BadRequest("فایل قالب باید DOCX و حداکثر ۵ مگابایت باشد.");

        var extension = Path.GetExtension(template.FileName);
        if (!string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("فقط فایل Word با فرمت DOCX پذیرفته می‌شود.");

        await using var input = template.OpenReadStream();
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        if (!IsValidDocx(bytes)) return BadRequest("ساختار فایل DOCX معتبر نیست.");

        var path = TemplatePath(companyId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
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
        return RedirectToPage();
    }

    public IActionResult OnPostRemoveAsync()
    {
        if (!IsTemplateAdmin) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var path = TemplatePath(companyId);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        return RedirectToPage();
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