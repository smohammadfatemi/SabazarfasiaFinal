using System.Security.Claims;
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
public sealed partial class IndexModel(PortalDbContext db) : PageModel
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".odt", ".ods" };

    [BindProperty] public IFormFile? ApprovedTemplate { get; set; }
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string DocumentType { get; set; } = "Form";
    [BindProperty] public int ChangeDocumentId { get; set; }
    [BindProperty] public string? ChangeReason { get; set; }
    [BindProperty] public int ChangeRequestId { get; set; }
    [BindProperty] public string? AssignedControllerUserId { get; set; }
    [BindProperty] public IFormFile? RevisedFile { get; set; }
    [BindProperty] public string? DecisionNote { get; set; }

    public IReadOnlyList<ControlledDocument> Documents { get; private set; } = [];
    public IReadOnlyList<DocumentChangeRequest> ChangeRequests { get; private set; } = [];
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
        await LoadPublicReferenceFileNamesAsync(ct);
        var docs = db.ControlledDocuments.AsNoTracking().Where(x => x.CompanyId == companyId);
        var allDocuments = await docs.OrderByDescending(x => x.UploadedAtUtc).Take(250).ToListAsync(ct);
        Documents = CanControl
            ? allDocuments.Where(x => !IsQuarantinedReference(x)).OrderBy(x => CategoryName(x)).ThenBy(x => DisplayTitle(x)).ToList()
            : allDocuments.Where(x => (x.Status == "Approved" && x.IsCurrent) || IsPublicReference(x)).OrderBy(x => CategoryName(x)).ThenBy(x => DisplayTitle(x)).ToList();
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
            StoredFileName = storedName, ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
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
        var changeReason = ChangeReason?.Trim() ?? string.Empty;
        if (changeReason.Length < 10 || changeReason.Length > 2000)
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
            ChangeReason = changeReason, RequestedByUserId = UserId!,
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
            ContentType = string.IsNullOrWhiteSpace(RevisedFile.ContentType) ? "application/octet-stream" : RevisedFile.ContentType,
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
        if (!doc.IsCurrent)
        {
            var previous = await db.ControlledDocuments.SingleOrDefaultAsync(x => x.CompanyId == companyId
                && x.DocumentCode == doc.DocumentCode && x.IsCurrent && x.Status == "Approved", ct);
            if (previous is not null)
            {
                previous.IsCurrent = false;
                previous.SupersededAtUtc = DateTime.UtcNow;
            }
            doc.IsCurrent = true;
        }
        doc.Status = "Approved"; doc.ApprovedByUserId = UserId;
        doc.ApprovedAtUtc = DateTime.UtcNow; doc.EffectiveAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetDownloadAsync(int id, CancellationToken ct)
    {
        await LoadAsync(ct);
        if (CompanyId is not int companyId) return Forbid();
        var doc = await db.ControlledDocuments.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == id && x.CompanyId == companyId, ct);
        if (doc is null || (!CanControl && !(doc.Status == "Approved" && doc.IsCurrent) && !IsPublicReference(doc)))
            return NotFound();
        var path = Path.Combine(PortalPersistentStorage.Root, "ControlledDocuments", companyId.ToString(), doc.StoredFileName);
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, doc.ContentType, doc.OriginalFileName);
    }
}
