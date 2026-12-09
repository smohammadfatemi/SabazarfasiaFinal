using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class IndexModel(PortalDbContext db, IWebHostEnvironment environment, IConfiguration configuration) : PageModel
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024;
    private static readonly Regex StoredPhotoName = new("^[a-f0-9]{32}\\.(jpg|png|webp)$", RegexOptions.Compiled);
    public IReadOnlyList<PersonnelRecord> People { get; private set; } = [];
    public HashSet<int> PhotoIds { get; private set; } = [];
    public bool CanManage { get; private set; }
    public int ActiveCount { get; private set; }
    public int OnLeaveCount { get; private set; }
    public int TerminatedCount { get; private set; }
    public int InactiveCount { get; private set; }

    [BindProperty] public string EmployeeNumber { get; set; } = "";
    [BindProperty] public string FirstName { get; set; } = "";
    [BindProperty] public string LastName { get; set; } = "";
    [BindProperty] public string Department { get; set; } = "";
    [BindProperty] public string PositionTitle { get; set; } = "";
    [BindProperty] public PersonnelEmploymentStatus EmploymentStatus { get; set; } = PersonnelEmploymentStatus.Active;
    [BindProperty] public DateOnly? HireDate { get; set; }
    [BindProperty] public string? WorkEmail { get; set; }
    [BindProperty] public string? WorkPhone { get; set; }
    [BindProperty] public string? Notes { get; set; }
    [BindProperty] public int EditId { get; set; }
    [BindProperty] public IFormFile? Photo { get; set; }
    public string SearchTerm { get; private set; } = "";

    private string PhotoFolder => Path.Combine(configuration["Portal:PrivateStoragePath"] ?? Path.Combine(Path.GetPathRoot(environment.ContentRootPath) ?? environment.ContentRootPath, "SabaWorkPortal_Data"), "PersonnelPhotos", db.CurrentCompanyId?.ToString() ?? "0");
    private string PhotoReferencePath(int id) => Path.Combine(PhotoFolder, id.ToString() + ".ref");

    private async Task<string?> GetCompanyRoleAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return null;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.UserId == userId && x.CompanyId == companyId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private static bool IsManager(string? role) => role is "CompanyAdmin" or "HRManager";
    private bool IsSuperAdmin => User.IsInRole("SuperAdmin");

    private async Task LoadAsync(string? search = null)
    {
        CanManage = IsSuperAdmin || IsManager(await GetCompanyRoleAsync());
        SearchTerm = search?.Trim() ?? "";
        var query = db.Personnel.AsNoTracking();
        if (SearchTerm.Length > 0)
            query = query.Where(x => x.EmployeeNumber.Contains(SearchTerm)
                || x.FirstName.Contains(SearchTerm) || x.LastName.Contains(SearchTerm)
                || x.Department.Contains(SearchTerm));
        People = await query.OrderBy(x => x.LastName).ThenBy(x => x.FirstName).Take(250).ToListAsync();
        Directory.CreateDirectory(PhotoFolder);
        PhotoIds = People.Where(x => System.IO.File.Exists(PhotoReferencePath(x.Id))).Select(x => x.Id).ToHashSet();
        ActiveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Active);
        OnLeaveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.OnLeave);
        TerminatedCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Terminated);
        InactiveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Inactive);
    }

    public async Task<IActionResult> OnGetAsync(string? q, int? edit)
    {
        if (db.CurrentCompanyId is null || (!IsSuperAdmin && await GetCompanyRoleAsync() is null)) return Forbid();
        if (edit.HasValue)
        {
            if (!IsSuperAdmin && !IsManager(await GetCompanyRoleAsync())) return Forbid();
            var row = await db.Personnel.AsNoTracking().SingleOrDefaultAsync(x => x.Id == edit.Value);
            if (row is null) return NotFound();
            EditId = row.Id; EmployeeNumber = row.EmployeeNumber; FirstName = row.FirstName;
            LastName = row.LastName; Department = row.Department; PositionTitle = row.PositionTitle;
            EmploymentStatus = row.EmploymentStatus; HireDate = row.HireDate;
            WorkEmail = row.WorkEmail; WorkPhone = row.WorkPhone; Notes = row.Notes;
        }
        await LoadAsync(q);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var role = await GetCompanyRoleAsync();
        if (!IsSuperAdmin && !IsManager(role)) return Forbid();
        if (db.CurrentCompanyId is null) return Forbid();

        EmployeeNumber = (EmployeeNumber ?? "").Trim();
        FirstName = (FirstName ?? "").Trim();
        LastName = (LastName ?? "").Trim();
        Department = (Department ?? "").Trim();
        PositionTitle = (PositionTitle ?? "").Trim();
        WorkEmail = string.IsNullOrWhiteSpace(WorkEmail) ? null : WorkEmail.Trim();
        WorkPhone = string.IsNullOrWhiteSpace(WorkPhone) ? null : WorkPhone.Trim();
        Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();

        if (EmployeeNumber.Length is < 1 or > 32 || FirstName.Length is < 1 or > 80
            || LastName.Length is < 1 or > 80 || Department.Length > 100 || PositionTitle.Length > 100
            || WorkEmail?.Length > 160 || WorkPhone?.Length > 32 || Notes?.Length > 1000
            || !Enum.IsDefined(EmploymentStatus))
        {
            ModelState.AddModelError(string.Empty, "اطلاعات واردشده معتبر نیست یا از طول مجاز بیشتر است.");
            await LoadAsync();
            return Page();
        }

        var duplicate = await db.Personnel.AnyAsync(x => x.EmployeeNumber == EmployeeNumber && x.Id != EditId);
        if (duplicate)
        {
            ModelState.AddModelError(nameof(EmployeeNumber), "این شماره پرسنلی قبلاً ثبت شده است.");
            await LoadAsync();
            return Page();
        }

        PersonnelRecord entity;
        if (EditId > 0)
            entity = await db.Personnel.SingleOrDefaultAsync(x => x.Id == EditId)
                ?? throw new InvalidOperationException("Personnel record not found.");
        else
        {
            entity = new PersonnelRecord { CompanyId = db.CurrentCompanyId.Value, CreatedAtUtc = DateTime.UtcNow };
            db.Personnel.Add(entity);
        }

        entity.EmployeeNumber = EmployeeNumber; entity.FirstName = FirstName; entity.LastName = LastName;
        entity.Department = Department; entity.PositionTitle = PositionTitle;
        entity.EmploymentStatus = EmploymentStatus; entity.HireDate = HireDate;
        entity.WorkEmail = WorkEmail; entity.WorkPhone = WorkPhone; entity.Notes = Notes;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToPage(new { edit = entity.Id });
    }

    public async Task<IActionResult> OnPostUploadPhotoAsync(int id)
    {
        var role = await GetCompanyRoleAsync();
        if (!IsSuperAdmin && !IsManager(role)) return Forbid();
        if (db.CurrentCompanyId is null) return Forbid();
        if (Photo is null || Photo.Length is <= 0 or > MaxPhotoBytes)
            return BadRequest("تصویر باید حداکثر ۲ مگابایت باشد.");

        var person = await db.Personnel.SingleOrDefaultAsync(x => x.Id == id);
        if (person is null) return NotFound();
        await using var input = Photo.OpenReadStream();
        var header = new byte[12];
        var read = await input.ReadAsync(header);
        var (extension, _) = DetectImage(header, read);
        if (extension is null) return BadRequest("فقط تصویر معتبر JPEG، PNG یا WebP پذیرفته می‌شود.");

        Directory.CreateDirectory(PhotoFolder);
        var newName = Guid.NewGuid().ToString("N") + extension;
        var fullPath = Path.Combine(PhotoFolder, newName);
        await using (var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            input.Position = 0;
            await Photo.CopyToAsync(output);
        }

        var referencePath = PhotoReferencePath(id);
        string? oldName = null;
        if (System.IO.File.Exists(referencePath)) oldName = await System.IO.File.ReadAllTextAsync(referencePath);
        var temporaryReference = referencePath + ".tmp";
        await System.IO.File.WriteAllTextAsync(temporaryReference, newName);
        System.IO.File.Move(temporaryReference, referencePath, true);
        if (!string.IsNullOrWhiteSpace(oldName) && StoredPhotoName.IsMatch(oldName))
        {
            var oldPath = Path.Combine(PhotoFolder, oldName);
            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetPhotoAsync(int id)
    {
        if (db.CurrentCompanyId is null || (!IsSuperAdmin && await GetCompanyRoleAsync() is null)) return Forbid();
        var person = await db.Personnel.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (person is null) return NotFound();
        var referencePath = PhotoReferencePath(id);
        if (!System.IO.File.Exists(referencePath)) return NotFound();
        var storedName = (await System.IO.File.ReadAllTextAsync(referencePath)).Trim();
        if (!StoredPhotoName.IsMatch(storedName)) return NotFound();
        var path = Path.Combine(PhotoFolder, storedName);
        if (!System.IO.File.Exists(path)) return NotFound();
        var contentType = Path.GetExtension(storedName).ToLowerInvariant() switch
        {
            ".jpg" => "image/jpeg", ".png" => "image/png", ".webp" => "image/webp", _ => "application/octet-stream"
        };
        Response.Headers["Cache-Control"] = "private, max-age=300";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, contentType);
    }

    private static (string? Extension, string? ContentType) DetectImage(byte[] b, int length)
    {
        if (length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
            && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A) return (".png", "image/png");
        if (length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return (".jpg", "image/jpeg");
        if (length >= 12 && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46
            && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return (".webp", "image/webp");
        return (null, null);
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id)
    {
        var role = await GetCompanyRoleAsync();
        if (!IsSuperAdmin && !IsManager(role)) return Forbid();
        var entity = await db.Personnel.SingleOrDefaultAsync(x => x.Id == id);
        if (entity is null) return NotFound();
        entity.EmploymentStatus = PersonnelEmploymentStatus.Terminated;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToPage();
    }
}


[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]