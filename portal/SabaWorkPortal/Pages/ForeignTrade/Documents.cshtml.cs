using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.ForeignTrade;

[Authorize]
[RequestSizeLimit(28_000_000)]
public sealed class DocumentsModel(PortalDbContext db, ICompanyScope companyScope, MenuPermissionService menuPermissions) : PageModel
{
    private const long MaxFileBytes = 25 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".jpg", ".jpeg", ".png", ".xlsx", ".docx" };
    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
        { [".pdf"]="application/pdf", [".jpg"]="image/jpeg", [".jpeg"]="image/jpeg", [".png"]="image/png", [".xlsx"]="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", [".docx"]="application/vnd.openxmlformats-officedocument.wordprocessingml.document" };

    [BindProperty] public UploadInput Input { get; set; } = new();
    [BindProperty] public IFormFile? UploadFile { get; set; }
    public IReadOnlyList<ForeignTradeDocument> Documents { get; private set; } = [];
    public IReadOnlyList<ForeignExportOrder> Orders { get; private set; } = [];
    public IReadOnlyList<ForeignCustomsDeclaration> Declarations { get; private set; } = [];
    public IReadOnlyList<ForeignExportShipment> Shipments { get; private set; } = [];
    public IReadOnlyList<ForeignExportShipmentContainer> Containers { get; private set; } = [];
    public IReadOnlyList<ForeignExportCost> Costs { get; private set; } = [];
    public string? Error { get; private set; }
    public string? Notice { get; private set; }
    public bool CanUpload { get; private set; }

    public sealed class UploadInput
    {
        [Required] public string RelatedEntityType { get; set; } = "Order";
        [Range(1, int.MaxValue)] public int RelatedEntityId { get; set; }
        [Required, StringLength(40)] public string DocumentCategory { get; set; } = "Contract";
        [Required, StringLength(200)] public string Title { get; set; } = "";
        [StringLength(1000)] public string Notes { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync(string? relatedEntityType, int? relatedEntityId, CancellationToken ct)
    {
        var canSales = await menuPermissions.CanAccessAsync(User, "Sales", ct);
        var canFinance = await menuPermissions.CanAccessAsync(User, "Finance", ct);
        if (!canSales && !canFinance) return Forbid();
        CanUpload = canSales;
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        if (relatedEntityType is not null && new[] { "Order", "Customs", "Shipment", "Container", "Cost" }.Contains(relatedEntityType, StringComparer.Ordinal))
            Input.RelatedEntityType = relatedEntityType;
        Input.RelatedEntityId = relatedEntityId ?? 0;
        await LoadAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        Input.RelatedEntityType = (Input.RelatedEntityType ?? "").Trim();
        Input.DocumentCategory = (Input.DocumentCategory ?? "").Trim();
        Input.Title = (Input.Title ?? "").Trim();
        Input.Notes = (Input.Notes ?? "").Trim();

        if (!await RelatedRecordExistsAsync(companyId, Input.RelatedEntityType, Input.RelatedEntityId, ct))
            ModelState.AddModelError(nameof(Input.RelatedEntityId), "رکورد مرتبط وجود ندارد یا متعلق به شرکت جاری نیست.");
        if (UploadFile is null || UploadFile.Length <= 0) ModelState.AddModelError(nameof(UploadFile), "فایل را انتخاب کنید.");
        else if (UploadFile.Length > MaxFileBytes) ModelState.AddModelError(nameof(UploadFile), "حداکثر حجم فایل ۲۵ مگابایت است.");
        var extension = UploadFile is null ? "" : Path.GetExtension(UploadFile.FileName);
        if (UploadFile is not null && !AllowedExtensions.Contains(extension))
            ModelState.AddModelError(nameof(UploadFile), "فقط PDF، تصویر JPG/PNG، فایل Excel و Word مجاز است.");

        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            await LoadAsync(companyId, ct);
            return Page();
        }

        var file = UploadFile!;
        var ext = extension.ToLowerInvariant();
        var header = new byte[8];
        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header.AsMemory(0, (int)Math.Min(header.Length, file.Length)), ct);
            if (!IsExpectedSignature(ext, header, read))
            {
                Error = "محتوای فایل با پسوند انتخاب‌شده سازگار نیست.";
                await LoadAsync(companyId, ct);
                return Page();
            }
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var storedName = Guid.NewGuid().ToString("N") + ext;
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SabaWorkPortal", "ForeignTradeDocuments", companyId.ToString());
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, storedName);
        try
        {
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await file.CopyToAsync(output, ct);
            await using var hashStream = System.IO.File.OpenRead(path);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(hashStream, ct));
            db.ForeignTradeDocuments.Add(new ForeignTradeDocument
            {
                CompanyId = companyId, RelatedEntityType = Input.RelatedEntityType,
                RelatedEntityId = Input.RelatedEntityId, DocumentCategory = Input.DocumentCategory,
                Title = Input.Title, OriginalFileName = Path.GetFileName(file.FileName),
                FileExtension = ext, ContentType = MimeTypes[ext], StoredFileName = storedName,
                Sha256 = hash, FileSize = file.Length, Notes = Input.Notes,
                UploadedByUserId = userId, UploadedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            throw;
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetDownloadAsync(int id, CancellationToken ct)
    {
        var canSales = await menuPermissions.CanAccessAsync(User, "Sales", ct);
        var canFinance = await menuPermissions.CanAccessAsync(User, "Finance", ct);
        if (!canSales && !canFinance) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        var document = await db.ForeignTradeDocuments.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (document is null) return NotFound();
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SabaWorkPortal", "ForeignTradeDocuments", companyId.ToString());
        var path = Path.Combine(folder, document.StoredFileName);
        if (!System.IO.File.Exists(path)) return NotFound();
        await using (var verifyStream = System.IO.File.OpenRead(path))
        {
            var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(verifyStream, ct));
            if (!CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(actualHash), Convert.FromHexString(document.Sha256)))
                return StatusCode(StatusCodes.Status409Conflict, "Ù…Ø­ØªÙˆØ§ÛŒ ÙØ§ÛŒÙ„ Ø¨Ø§ Ù‡Ø´ Ø«Ø¨Øªâ€ŒØ´Ø¯Ù‡ Ù…Ø·Ø§Ø¨Ù‚Øª Ù†Ø¯Ø§Ø±Ø¯.");
        }
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return File(stream, document.ContentType, document.OriginalFileName);
    }

    private async Task<bool> RelatedRecordExistsAsync(int companyId, string type, int id, CancellationToken ct) => type switch
    {
        "Order" => await db.ForeignExportOrders.AnyAsync(x => x.CompanyId == companyId && x.Id == id, ct),
        "Customs" => await db.ForeignCustomsDeclarations.AnyAsync(x => x.CompanyId == companyId && x.Id == id, ct),
        "Shipment" => await db.ForeignExportShipments.AnyAsync(x => x.CompanyId == companyId && x.Id == id, ct),
        "Container" => await db.ForeignExportShipmentContainers.AnyAsync(x => x.CompanyId == companyId && x.Id == id, ct),
        "Cost" => await db.ForeignExportCosts.AnyAsync(x => x.CompanyId == companyId && x.Id == id, ct),
        _ => false
    };

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        CanUpload = await menuPermissions.CanAccessAsync(User, "Sales", ct);
        Documents = await db.ForeignTradeDocuments.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.UploadedAtUtc).Take(500).ToListAsync(ct);
        Orders = await db.ForeignExportOrders.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        Declarations = await db.ForeignCustomsDeclarations.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        Shipments = await db.ForeignExportShipments.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        Containers = await db.ForeignExportShipmentContainers.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        Costs = await db.ForeignExportCosts.AsNoTracking().Where(x => x.CompanyId == companyId).OrderByDescending(x => x.CreatedAtUtc).Take(500).ToListAsync(ct);
    }

    public string RelatedEntityLabel(string type) => type switch
    {
        "Order" => "\u0642\u0631\u0627\u0631\u062f\u0627\u062f \u0635\u0627\u062f\u0631\u0627\u062a\u06cc",
        "Customs" => "\u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u06af\u0645\u0631\u06a9\u06cc",
        "Shipment" => "\u0645\u062d\u0645\u0648\u0644\u0647 \u062d\u0645\u0644",
        "Container" => "\u06a9\u0627\u0646\u062a\u06cc\u0646\u0631",
        "Cost" => "\u0647\u0632\u06cc\u0646\u0647 \u0645\u0633\u062a\u0642\u06cc\u0645",
        _ => "\u0633\u0627\u06cc\u0631"
    };

    public string CategoryLabel(string category) => category switch
    {
        "Contract" => "\u0642\u0631\u0627\u0631\u062f\u0627\u062f",
        "ProformaInvoice" => "\u067e\u06cc\u0634\u200c\u0641\u0627\u06a9\u062a\u0648\u0631",
        "CommercialInvoice" => "\u0641\u0627\u06a9\u062a\u0648\u0631 \u062a\u062c\u0627\u0631\u06cc",
        "PackingList" => "\u0644\u06cc\u0633\u062a \u0628\u0633\u062a\u0647\u200c\u0628\u0646\u062f\u06cc",
        "CertificateOfOrigin" => "\u06af\u0648\u0627\u0647\u06cc \u0645\u0628\u062f\u0623",
        "CustomsDeclaration" => "\u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u06af\u0645\u0631\u06a9\u06cc",
        "BillOfLading" => "\u0628\u0627\u0631\u0646\u0627\u0645\u0647",
        "Insurance" => "\u0628\u06cc\u0645\u0647\u200c\u0646\u0627\u0645\u0647",
        "PaymentEvidence" => "\u0645\u062f\u0631\u06a9 \u062f\u0631\u06cc\u0627\u0641\u062a \u0648\u062c\u0647",
        "CostReceipt" => "\u0633\u0646\u062f \u067e\u0634\u062a\u06cc\u0628\u0627\u0646 \u0647\u0632\u06cc\u0646\u0647",
        _ => "\u0633\u0627\u06cc\u0631"
    };
    private static bool IsExpectedSignature(string ext, byte[] bytes, int read) => ext switch
    {
        ".pdf" => read >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D,
        ".jpg" or ".jpeg" => read >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
        ".png" => read >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A,
        ".xlsx" or ".docx" => read >= 4 && bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04,
        _ => false
    };
}
