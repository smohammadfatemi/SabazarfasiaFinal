using System.Security.Claims;
using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Xml;
using System.Xml.Linq;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Forms;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".odt", ".ods" };

    [BindProperty] public IFormFile? ApprovedTemplate { get; set; }
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string DocumentType { get; set; } = "Form";
    [BindProperty] public int ChangeDocumentId { get; set; }
    [BindProperty] public string ChangeReason { get; set; } = "";
    [BindProperty] public int ChangeRequestId { get; set; }
    [BindProperty] public string? AssignedControllerUserId { get; set; }
    [BindProperty] public IFormFile? RevisedFile { get; set; }
    [BindProperty] public string? DecisionNote { get; set; }

    public IReadOnlyList<ControlledDocument> Documents { get; private set; } = [];
    public IReadOnlyList<DocumentChangeRequest> ChangeRequests { get; private set; } = [];
    public IReadOnlyList<QualityInsight> Intelligence { get; private set; } = [];
    public IReadOnlyList<PortalUser> Controllers { get; private set; } = [];
    public bool CanControl { get; private set; }
    public bool CanApprove { get; private set; }
    public string? Notice { get; private set; }

    private int? CompanyId => db.CurrentCompanyId;
    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task LoadAsync(CancellationToken ct)
    {
        if (CompanyId is not int companyId) return;
        var membership = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync(ct);
        CanApprove = User.IsInRole("SuperAdmin") || membership == "CompanyAdmin";
        CanControl = CanApprove || membership == "DocumentController";
        var docs = db.ControlledDocuments.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (!CanControl) docs = docs.Where(x => x.Status == "Approved" && x.IsCurrent);
        Documents = await docs.OrderByDescending(x => x.UploadedAtUtc).Take(250).ToListAsync(ct);
        ChangeRequests = CanControl
            ? await db.DocumentChangeRequests.AsNoTracking().Where(x => x.CompanyId == companyId)
                .OrderByDescending(x => x.RequestedAtUtc).Take(150).ToListAsync(ct)
            : await db.DocumentChangeRequests.AsNoTracking().Where(x => x.CompanyId == companyId && x.RequestedByUserId == UserId)
                .OrderByDescending(x => x.RequestedAtUtc).Take(100).ToListAsync(ct);
        Controllers = CanApprove
            ? await (from m in db.CompanyMemberships.AsNoTracking()
                     join u in db.Users.AsNoTracking() on m.UserId equals u.Id
                     where m.CompanyId == companyId && m.IsActive && (m.Role == "DocumentController" || m.Role == "CompanyAdmin")
                     select u).Distinct().OrderBy(x => x.UserName).ToListAsync(ct)
            : [];
        BuildIntelligence();
    }

    private void BuildIntelligence() => Intelligence = ControlledDocumentIntelligenceService.Analyze(Documents, ChangeRequests);

    private static async Task<bool> HasAllowedSignatureAsync(IFormFile file, CancellationToken ct)
    {
        var header = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = 0;
        while (read < header.Length)
        {
            var count = await stream.ReadAsync(header.AsMemory(read), ct);
            if (count == 0) break;
            read += count;
        }
        return ControlledDocumentFileIntegrity.IsAllowedSignature(
            Path.GetExtension(file.FileName), header.AsSpan(0, read));
    }

    public async Task OnGetAsync(CancellationToken ct) => await LoadAsync(ct);

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken ct)
    {
        await LoadAsync(ct);
        if (!CanControl) return Forbid();
        if (CompanyId is not int companyId || string.IsNullOrWhiteSpace(UserId)) return Forbid();
        if (string.IsNullOrWhiteSpace(Title) || Title.Trim().Length > 200)
            ModelState.AddModelError(nameof(Title), "عنوان سند الزامی و حداکثر ۲۰۰ نویسه است.");
        if (DocumentType is not ("Form" or "Procedure" or "WorkInstruction" or "Regulation" or "Policy"))
            ModelState.AddModelError(nameof(DocumentType), "نوع سند معتبر نیست.");
        if (ApprovedTemplate is null || ApprovedTemplate.Length == 0 || ApprovedTemplate.Length > MaxFileBytes)
            ModelState.AddModelError(nameof(ApprovedTemplate), "فایل الزامی است و حداکثر حجم مجاز ۱۰ مگابایت است.");
        else if (!AllowedExtensions.Contains(Path.GetExtension(ApprovedTemplate.FileName)))
            ModelState.AddModelError(nameof(ApprovedTemplate), "فقط PDF، Word و Excel مجاز است.");
        else if (!await HasAllowedSignatureAsync(ApprovedTemplate, ct))
            ModelState.AddModelError(nameof(ApprovedTemplate), "\u0645\u062d\u062a\u0648\u0627\u06cc \u0641\u0627\u06cc\u0644 \u0628\u0627 \u067e\u0633\u0648\u0646\u062f \u0622\u0646 \u0645\u0637\u0627\u0628\u0642\u062a \u0646\u062f\u0627\u0631\u062f.");
        if (!ModelState.IsValid) return Page();

        var file = ApprovedTemplate!;
        var storedName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var root = Path.Combine(PortalPersistentStorage.Root, "ControlledDocuments", companyId.ToString());
        Directory.CreateDirectory(root);
        var fullPath = Path.Combine(root, storedName);
        await using (var stream = System.IO.File.Create(fullPath)) await file.CopyToAsync(stream, ct);
        string hash;
        await using (var stream = System.IO.File.OpenRead(fullPath))
            hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));

        var document = new ControlledDocument
        {
            CompanyId = companyId, DocumentCode = $"PENDING-{Guid.NewGuid():N}", Title = Title.Trim(),
            DocumentType = DocumentType, OriginalFileName = Path.GetFileName(file.FileName),
            StoredFileName = storedName, ContentType = ControlledDocumentFileIntegrity.GetContentType(Path.GetExtension(file.FileName)),
            FileSize = file.Length, Sha256 = hash, UploadedByUserId = UserId!,
            Status = "PendingApproval", Version = "1.0", IsCurrent = true
        };
        db.ControlledDocuments.Add(document);
        await db.SaveChangesAsync(ct);
        var prefix = DocumentType switch { "Form" => "FRM", "Procedure" => "SOP", "WorkInstruction" => "WI", "Regulation" => "REG", _ => "POL" };
        document.DocumentCode = $"{prefix}-{document.Id:D6}";
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRequestChangeAsync(CancellationToken ct)
    {
        await LoadAsync(ct);
        if (CompanyId is not int companyId || string.IsNullOrWhiteSpace(UserId)) return Forbid();
        if (ChangeReason.Trim().Length < 10 || ChangeReason.Trim().Length > 2000)
        {
            ModelState.AddModelError(nameof(ChangeReason), "علت تغییر باید حداقل ۱۰ و حداکثر ۲۰۰۰ نویسه باشد.");
            return Page();
        }
        var document = await db.ControlledDocuments.SingleOrDefaultAsync(x => x.Id == ChangeDocumentId
            && x.CompanyId == companyId && x.IsCurrent && x.Status == "Approved", ct);
        if (document is null) return NotFound();
        var openChangeExists = await db.DocumentChangeRequests.AnyAsync(x => x.CompanyId == companyId
            && x.ControlledDocumentId == document.Id
            && (x.Status == "PendingApproval" || x.Status == "ApprovedForRevision" || x.Status == "RevisionSubmitted"), ct);
        if (openChangeExists)
            return BadRequest("برای این سند یک درخواست تغییر باز وجود دارد؛ ابتدا همان درخواست تعیین تکلیف شود.");

        db.DocumentChangeRequests.Add(new DocumentChangeRequest
        {
            CompanyId = companyId, ControlledDocumentId = document.Id,
            ChangeReason = ChangeReason.Trim(), RequestedByUserId = UserId!,
            Status = "PendingApproval"
        });
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveChangeAsync(CancellationToken ct)
    {
        await LoadAsync(ct);
        if (!CanApprove || CompanyId is not int companyId || string.IsNullOrWhiteSpace(UserId)) return Forbid();
        var request = await db.DocumentChangeRequests.SingleOrDefaultAsync(x => x.Id == ChangeRequestId
            && x.CompanyId == companyId && x.Status == "PendingApproval", ct);
        if (request is null) return NotFound();
        if (string.IsNullOrWhiteSpace(AssignedControllerUserId)) return BadRequest("کارشناس کنترل مستندات باید تعیین شود.");
        var allowed = await db.CompanyMemberships.AnyAsync(x => x.CompanyId == companyId
            && x.UserId == AssignedControllerUserId && x.IsActive
            && (x.Role == "DocumentController" || x.Role == "CompanyAdmin"), ct);
        if (!allowed) return BadRequest("کارشناس انتخاب‌شده مجوز کنترل مستندات ندارد.");
        request.Status = "ApprovedForRevision";
        request.ApprovedByUserId = UserId;
        request.AssignedControllerUserId = AssignedControllerUserId;
        request.DecisionNote = DecisionNote?.Trim();
        request.DecidedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectChangeAsync(CancellationToken ct)
    {
        await LoadAsync(ct);
        if (!CanApprove || CompanyId is not int companyId || string.IsNullOrWhiteSpace(UserId)) return Forbid();
        var request = await db.DocumentChangeRequests.SingleOrDefaultAsync(x => x.Id == ChangeRequestId
            && x.CompanyId == companyId && x.Status == "PendingApproval", ct);
        if (request is null) return NotFound();
        if (string.IsNullOrWhiteSpace(DecisionNote)) return BadRequest("علت رد درخواست الزامی است.");
        request.Status = "Rejected"; request.ApprovedByUserId = UserId;
        request.DecisionNote = DecisionNote.Trim(); request.DecidedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApplyRevisionAsync(CancellationToken ct)
    {
        await LoadAsync(ct);
        if (CompanyId is not int companyId || string.IsNullOrWhiteSpace(UserId)) return Forbid();
        var request = await db.DocumentChangeRequests.SingleOrDefaultAsync(x => x.Id == ChangeRequestId
            && x.CompanyId == companyId && x.Status == "ApprovedForRevision"
            && x.AssignedControllerUserId == UserId, ct);
        if (request is null) return Forbid();
        if (RevisedFile is null || RevisedFile.Length == 0 || RevisedFile.Length > MaxFileBytes
            || !AllowedExtensions.Contains(Path.GetExtension(RevisedFile.FileName)))
            return BadRequest("فایل نسخه اصلاح‌شده الزامی است؛ حداکثر حجم ۱۰ مگابایت و فقط PDF، Word یا Excel مجاز است.");
        if (!await HasAllowedSignatureAsync(RevisedFile, ct))
            return BadRequest("\u0645\u062d\u062a\u0648\u0627\u06cc \u0641\u0627\u06cc\u0644 \u0628\u0627 \u067e\u0633\u0648\u0646\u062f \u0622\u0646 \u0645\u0637\u0627\u0628\u0642\u062a \u0646\u062f\u0627\u0631\u062f.");
        var previous = await db.ControlledDocuments.SingleAsync(x => x.Id == request.ControlledDocumentId
            && x.CompanyId == companyId && x.Status == "Approved", ct);
        var storedName = $"{Guid.NewGuid():N}{Path.GetExtension(RevisedFile.FileName).ToLowerInvariant()}";
        var root = Path.Combine(PortalPersistentStorage.Root, "ControlledDocuments", companyId.ToString());
        Directory.CreateDirectory(root);
        var fullPath = Path.Combine(root, storedName);
        await using (var stream = System.IO.File.Create(fullPath)) await RevisedFile.CopyToAsync(stream, ct);
        string hash;
        await using (var stream = System.IO.File.OpenRead(fullPath))
            hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
        var versionParts = previous.Version.Split('.');
        var major = int.TryParse(versionParts[0], out var m) ? m : 1;
        var minor = versionParts.Length > 1 && int.TryParse(versionParts[1], out var n) ? n + 1 : 1;
        var next = new ControlledDocument
        {
            CompanyId = companyId, DocumentCode = previous.DocumentCode, Title = previous.Title,
            DocumentType = previous.DocumentType, Version = $"{major}.{minor}", Status = "PendingApproval",
            OriginalFileName = Path.GetFileName(RevisedFile.FileName), StoredFileName = storedName,
            ContentType = ControlledDocumentFileIntegrity.GetContentType(Path.GetExtension(RevisedFile.FileName)),
            FileSize = RevisedFile.Length, Sha256 = hash, UploadedByUserId = UserId, IsCurrent = false
        };
        db.ControlledDocuments.Add(next);
        request.Status = "RevisionSubmitted"; request.AppliedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveDocumentAsync(int id, CancellationToken ct)
    {
        await LoadAsync(ct);
        if (!CanApprove || CompanyId is not int companyId || string.IsNullOrWhiteSpace(UserId)) return Forbid();
        var doc = await db.ControlledDocuments.SingleOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId
            && x.Status == "PendingApproval", ct);
        if (doc is null) return NotFound();
        if (!ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            PortalPersistentStorage.Root, companyId, doc, out _))
            return StatusCode(409, "\u0635\u062d\u062a \u0641\u0627\u06cc\u0644 \u0633\u0646\u062f \u062a\u0623\u06cc\u06cc\u062f \u0646\u0634\u062f\u061b \u0641\u0631\u0622\u06cc\u0646\u062f \u0627\u0646\u062a\u0634\u0627\u0631 \u0645\u062a\u0648\u0642\u0641 \u0634\u062f.");
        if (!doc.IsCurrent)
        {
            var previous = await db.ControlledDocuments.SingleOrDefaultAsync(x => x.CompanyId == companyId
                && x.DocumentCode == doc.DocumentCode && x.IsCurrent && x.Status == "Approved", ct);
            if (previous is null) return BadRequest("\u0646\u0633\u062e\u0647 \u0642\u0628\u0644\u06cc \u0628\u0631\u0627\u06cc \u0627\u06cc\u0646 \u0628\u0627\u0632\u0646\u06af\u0631\u06cc \u067e\u06cc\u062f\u0627 \u0646\u0634\u062f.");
            if (!ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
                PortalPersistentStorage.Root, companyId, previous, out _))
                return StatusCode(409, "\u0635\u062d\u062a \u0646\u0633\u062e\u0647 \u0642\u0628\u0644\u06cc \u062a\u0623\u06cc\u06cc\u062f \u0646\u0634\u062f\u061b \u0627\u0646\u062a\u0634\u0627\u0631 \u0646\u0633\u062e\u0647 \u062c\u062f\u06cc\u062f \u0645\u062a\u0648\u0642\u0641 \u0634\u062f.");
            previous.IsCurrent = false;
            previous.SupersededAtUtc = DateTime.UtcNow;
            var completedRequest = await db.DocumentChangeRequests
                .Where(x => x.CompanyId == companyId
                    && x.ControlledDocumentId == previous.Id
                    && x.Status == "RevisionSubmitted")
                .OrderByDescending(x => x.RequestedAtUtc)
                .FirstOrDefaultAsync(ct);
            if (completedRequest is not null)
            {
                completedRequest.Status = "Completed";
                completedRequest.ApprovedByUserId = UserId;
                completedRequest.DecidedAtUtc = DateTime.UtcNow;
                completedRequest.DecisionNote = string.IsNullOrWhiteSpace(completedRequest.DecisionNote)
                    ? "\u0646\u0633\u062e\u0647 \u062c\u062f\u06cc\u062f \u062a\u0623\u06cc\u06cc\u062f \u0648 \u062c\u0627\u06cc\u06af\u0632\u06cc\u0646 \u0646\u0633\u062e\u0647 \u0642\u0628\u0644 \u0634\u062f."
                    : completedRequest.DecisionNote;
            }
            doc.IsCurrent = true;
        }
        doc.Status = "Approved"; doc.ApprovedByUserId = UserId;
        doc.ApprovedAtUtc = DateTime.UtcNow; doc.EffectiveAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetPreviewAsync(int id, CancellationToken ct)
    {
        await LoadAsync(ct);
        if (CompanyId is not int companyId) return Forbid();
        var doc = await db.ControlledDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id
            && x.CompanyId == companyId && (CanControl || (x.Status == "Approved" && x.IsCurrent)), ct);
        if (doc is null) return NotFound();

        if (!ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            PortalPersistentStorage.Root, companyId, doc, out var fullPath))
            return StatusCode(409, "\u0635\u062d\u062a \u0641\u0627\u06cc\u0644 \u0633\u0646\u062f \u062a\u0623\u06cc\u06cc\u062f \u0646\u0634\u062f\u061b \u0645\u0634\u0627\u0647\u062f\u0647 \u0645\u062a\u0648\u0642\u0641 \u0634\u062f.");

        var extension = Path.GetExtension(doc.OriginalFileName).ToLowerInvariant();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (extension == ".pdf")
        {
            Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'self'; object-src 'none'";
            Response.Headers["Content-Disposition"] = "inline";
            return new PhysicalFileResult(fullPath, "application/pdf") { EnableRangeProcessing = true };
        }

        if (extension is not (".docx" or ".xlsx" or ".odt" or ".ods"))
            return BadRequest("\u067e\u06cc\u0634\u200c\u0646\u0645\u0627\u06cc\u0634 \u0641\u0631\u0645\u062a \u0642\u062f\u06cc\u0645\u06cc \u0641\u0639\u0627\u0644 \u0646\u06cc\u0633\u062a. \u0641\u0627\u06cc\u0644 \u0631\u0627 \u0628\u0647 PDF \u062a\u0628\u062f\u06cc\u0644 \u06a9\u0646\u06cc\u062f.");

        try
        {
            var html = BuildOfficePreview(doc.Title, fullPath, extension);
            Response.Headers["Content-Security-Policy"] = "default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'";
            return Content(html, "text/html; charset=utf-8");
        }
        catch (InvalidDataException)
        {
            return BadRequest("\u0645\u062d\u062a\u0648\u0627\u06cc \u0641\u0627\u06cc\u0644 \u0628\u0631\u0627\u06cc \u067e\u06cc\u0634\u200c\u0646\u0645\u0627\u06cc\u0634 \u0645\u0639\u062a\u0628\u0631 \u0646\u06cc\u0633\u062a.");
        }
        catch (XmlException)
        {
            return BadRequest("\u0633\u0627\u062e\u062a\u0627\u0631 \u062f\u0627\u062e\u0644\u06cc \u0641\u0627\u06cc\u0644 \u0642\u0627\u0628\u0644 \u062e\u0648\u0627\u0646\u062f\u0646 \u0646\u06cc\u0633\u062a.");
        }
    }

    private static string BuildOfficePreview(string title, string path, string extension)
    {
        var safeTitle = HtmlEncoder.Default.Encode(title);
        using var archive = ZipFile.OpenRead(path);
        if (archive.Entries.Sum(x => x.Length) > 40L * 1024 * 1024)
            throw new InvalidDataException("Preview size limit exceeded.");

        var body = new System.Text.StringBuilder();
        if (extension == ".docx")
        {
            var entry = archive.GetEntry("word/document.xml") ?? throw new InvalidDataException("Missing document body.");
            using var stream = entry.Open();
            var xml = XDocument.Load(stream);
            XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            foreach (var paragraph in xml.Descendants(w + "p").Take(350))
            {
                var value = string.Concat(paragraph.Descendants(w + "t").Select(x => x.Value));
                if (!string.IsNullOrWhiteSpace(value))
                    body.Append("<p>").Append(HtmlEncoder.Default.Encode(value)).Append("</p>");
            }
        }
        else if (extension == ".xlsx")
        {
            var ns = XNamespace.Get("http://schemas.openxmlformats.org/spreadsheetml/2006/main");
            var shared = new List<string>();
            var sharedEntry = archive.GetEntry("xl/sharedStrings.xml");
            if (sharedEntry is not null)
            {
                using var sharedStream = sharedEntry.Open();
                var sharedXml = XDocument.Load(sharedStream);
                shared = sharedXml.Descendants(ns + "si")
                    .Select(si => string.Concat(si.Descendants(ns + "t").Select(t => t.Value)))
                    .Take(10000).ToList();
            }
            var sheet = archive.GetEntry("xl/worksheets/sheet1.xml") ?? throw new InvalidDataException("Missing first worksheet.");
            using var sheetStream = sheet.Open();
            var sheetXml = XDocument.Load(sheetStream);
            body.Append("<div class='table-wrap'><table><tbody>");
            foreach (var row in sheetXml.Descendants(ns + "row").Take(150))
            {
                body.Append("<tr>");
                foreach (var cell in row.Elements(ns + "c").Take(24))
                {
                    var value = cell.Element(ns + "v")?.Value ?? string.Concat(cell.Descendants(ns + "t").Select(t => t.Value));
                    if (string.Equals((string?)cell.Attribute("t"), "s", StringComparison.Ordinal)
                        && int.TryParse(value, out var index) && index >= 0 && index < shared.Count)
                        value = shared[index];
                    body.Append("<td>").Append(HtmlEncoder.Default.Encode(value)).Append("</td>");
                }
                body.Append("</tr>");
            }
            body.Append("</tbody></table></div>");
        }
        else
        {
            var entry = archive.GetEntry("content.xml") ?? throw new InvalidDataException("Missing office document content.");
            using var stream = entry.Open();
            var xml = XDocument.Load(stream);
            foreach (var paragraph in xml.Descendants().Where(x => x.Name.LocalName is "p" or "h").Take(350))
            {
                var value = string.Concat(paragraph.DescendantNodes().OfType<XText>().Select(x => x.Value));
                if (!string.IsNullOrWhiteSpace(value))
                    body.Append("<p>").Append(HtmlEncoder.Default.Encode(value)).Append("</p>");
            }
        }

        if (body.Length == 0) body.Append("<p>محتوای متنی قابل نمایش در این سند پیدا نشد.</p>");
        return "<!doctype html><html lang='fa' dir='rtl'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'><title>"
            + safeTitle + "</title><style>body{margin:0;padding:28px;background:#f7f4f5;color:#30252a;font:15px/2.1 Tahoma,Arial,sans-serif}.paper{max-width:1000px;margin:auto;padding:32px;background:#fff;border:1px solid #eadde2;border-radius:16px;box-shadow:0 10px 30px #3f0b1c12}h1{font-size:22px;color:#5b1027;border-bottom:2px solid #eadde2;padding-bottom:14px}.table-wrap{overflow:auto}table{border-collapse:collapse;width:100%}td{border:1px solid #e8e0e3;padding:8px;min-width:80px;white-space:pre-wrap}p{margin:0 0 12px}@media(max-width:700px){body{padding:8px}.paper{padding:16px}}</style></head><body><main class='paper'><h1>"
            + safeTitle + "</h1>" + body + "</main></body></html>";
    }
    public async Task<IActionResult> OnGetDownloadAsync(int id, CancellationToken ct)
    {
        await LoadAsync(ct);
        if (CompanyId is not int companyId) return Forbid();
        var doc = await db.ControlledDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id
            && x.CompanyId == companyId && (CanControl || (x.Status == "Approved" && x.IsCurrent)), ct);
        if (doc is null) return NotFound();
        if (!ControlledDocumentFileIntegrity.TryResolveVerifiedFile(
            PortalPersistentStorage.Root, companyId, doc, out var path))
            return StatusCode(409, "\u0635\u062d\u062a \u0641\u0627\u06cc\u0644 \u0633\u0646\u062f \u062a\u0623\u06cc\u06cc\u062f \u0646\u0634\u062f\u061b \u062f\u0631\u06cc\u0627\u0641\u062a \u0645\u062a\u0648\u0642\u0641 \u0634\u062f.");
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, ControlledDocumentFileIntegrity.GetContentType(Path.GetExtension(doc.OriginalFileName)), doc.OriginalFileName);
    }
}
