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
[RequestSizeLimit(3 * 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = 3 * 1024 * 1024)]
public sealed class IndexModel(PortalDbContext db, IWebHostEnvironment environment, IConfiguration configuration) : PageModel
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024;
    private static readonly Regex StoredPhotoName = new("^[a-f0-9]{32}\\.(jpg|png|webp)$", RegexOptions.Compiled);
    private const string NewNumberPlaceholderPrefix = "__NEW__";

    public IReadOnlyList<PersonnelRecord> People { get; private set; } = [];
    public HashSet<int> PhotoIds { get; private set; } = [];
    public bool CanManage { get; private set; }
    public int ActiveCount { get; private set; }
    public int OnLeaveCount { get; private set; }
    public int TerminatedCount { get; private set; }
    public int InactiveCount { get; private set; }
    public int PendingReviewCount { get; private set; }
    public sealed record DepartmentCountPoint(string Name, int Count);
    public IReadOnlyList<DepartmentCountPoint> DepartmentCounts { get; private set; } = [];
    public int DepartmentMaximum { get; private set; }
    public string? GeneratedEmployeeNumber { get; private set; }
    public string? PhotoMessage => TempData["PersonnelPhotoMessage"] as string;
    public string SearchTerm { get; private set; } = "";

    [BindProperty] public string EmployeeNumber { get; set; } = "";
    [BindProperty] public string FirstName { get; set; } = "";
    [BindProperty] public string LastName { get; set; } = "";
    [BindProperty] public string? FatherName { get; set; }
    [BindProperty] public string? NationalCode { get; set; }
    [BindProperty] public DateOnly? BirthDate { get; set; }
    [BindProperty] public string? MobilePhone { get; set; }
    [BindProperty] public string? HomePhone { get; set; }
    [BindProperty] public string? PersonalEmail { get; set; }
    [BindProperty] public string? HomeAddress { get; set; }
    [BindProperty] public string? EmploymentType { get; set; }
    [BindProperty] public bool EmploymentStatusConfirmed { get; set; } = true;
    [BindProperty] public string Department { get; set; } = "";
    [BindProperty] public string PositionTitle { get; set; } = "";
    [BindProperty] public PersonnelEmploymentStatus EmploymentStatus { get; set; } = PersonnelEmploymentStatus.Active;
    [BindProperty] public DateOnly? HireDate { get; set; }
    [BindProperty] public string? WorkEmail { get; set; }
    [BindProperty] public string? WorkPhone { get; set; }
    [BindProperty] public string? Notes { get; set; }
    [BindProperty] public int EditId { get; set; }
    [BindProperty] public IFormFile? Photo { get; set; }

    private string PhotoFolder => Path.Combine(
        configuration["Portal:PrivateStoragePath"] ?? Path.Combine(Path.GetPathRoot(environment.ContentRootPath) ?? environment.ContentRootPath, "SabaWorkPortal_Data"),
        "PersonnelPhotos",
        db.CurrentCompanyId?.ToString() ?? "0");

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

    private bool HasValidPhoto(int personId)
    {
        var referencePath = PhotoReferencePath(personId);
        if (!System.IO.File.Exists(referencePath)) return false;
        var storedName = System.IO.File.ReadAllText(referencePath).Trim();
        return StoredPhotoName.IsMatch(storedName) && System.IO.File.Exists(Path.Combine(PhotoFolder, storedName));
    }

    private async Task LoadAsync(string? search = null)
    {
        CanManage = IsSuperAdmin || IsManager(await GetCompanyRoleAsync());
        SearchTerm = search?.Trim() ?? "";
        var query = db.Personnel.AsNoTracking()
            .Where(x => x.EmploymentStatus != PersonnelEmploymentStatus.Terminated);
        if (SearchTerm.Length > 0)
            query = query.Where(x => x.EmployeeNumber.Contains(SearchTerm)
                || x.FirstName.Contains(SearchTerm) || x.LastName.Contains(SearchTerm)
                || x.Department.Contains(SearchTerm));
        People = await query.OrderBy(x => x.LastName).ThenBy(x => x.FirstName).Take(250).ToListAsync();
        Directory.CreateDirectory(PhotoFolder);
        PhotoIds = People.Where(x => HasValidPhoto(x.Id)).Select(x => x.Id).ToHashSet();
        ActiveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Active);
        OnLeaveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.OnLeave);
        TerminatedCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Terminated);
        InactiveCount = await db.Personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Inactive);
        PendingReviewCount = await db.Personnel.CountAsync(x => !x.EmploymentStatusConfirmed);
        DepartmentCounts = await db.Personnel.AsNoTracking()
            .GroupBy(x => string.IsNullOrWhiteSpace(x.Department) ? "بدون واحد سازمانی" : x.Department.Trim())
            .Select(group => new DepartmentCountPoint(group.Key, group.Count()))
            .OrderByDescending(item => item.Count).ThenBy(item => item.Name)
            .Take(8).ToListAsync();
        DepartmentMaximum = DepartmentCounts.Count == 0 ? 0 : DepartmentCounts.Max(item => item.Count);
        if (EditId > 0)
            GeneratedEmployeeNumber = await db.Personnel.AsNoTracking()
                .Where(x => x.Id == EditId).Select(x => x.EmployeeNumber).FirstOrDefaultAsync();
    }

    public async Task<IActionResult> OnGetAsync(string? q, int? edit)
    {
        if (db.CurrentCompanyId is null || (!IsSuperAdmin && await GetCompanyRoleAsync() is null)) return Forbid();
        if (edit.HasValue)
        {
            if (!IsSuperAdmin && !IsManager(await GetCompanyRoleAsync())) return Forbid();
            var row = await db.Personnel.AsNoTracking().SingleOrDefaultAsync(x => x.Id == edit.Value);
            if (row is null) return NotFound();
            EditId = row.Id;
            EmployeeNumber = row.EmployeeNumber;
            FirstName = row.FirstName;
            LastName = row.LastName;
            FatherName = row.FatherName;
            NationalCode = row.NationalCode;
            BirthDate = row.BirthDate;
            MobilePhone = row.MobilePhone;
            HomePhone = row.HomePhone;
            PersonalEmail = row.PersonalEmail;
            HomeAddress = row.HomeAddress;
            EmploymentType = row.EmploymentType;
            EmploymentStatusConfirmed = row.EmploymentStatusConfirmed;
            Department = row.Department;
            PositionTitle = row.PositionTitle;
            EmploymentStatus = row.EmploymentStatus;
            HireDate = row.HireDate;
            WorkEmail = row.WorkEmail;
            WorkPhone = row.WorkPhone;
            Notes = row.Notes;
            GeneratedEmployeeNumber = row.EmployeeNumber;
        }
        await LoadAsync(q);
        return Page();
    }

    private static string FormatEmployeeNumber(int companyId, int personnelId)
        => $"C{companyId:00}-EMP-{personnelId:000000}";

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var role = await GetCompanyRoleAsync();
        if (!IsSuperAdmin && !IsManager(role)) return Forbid();
        if (db.CurrentCompanyId is not int companyId) return Forbid();

        FirstName = (FirstName ?? "").Trim();
        LastName = (LastName ?? "").Trim();
        Department = (Department ?? "").Trim();
        PositionTitle = (PositionTitle ?? "").Trim();
        WorkEmail = string.IsNullOrWhiteSpace(WorkEmail) ? null : WorkEmail.Trim();
        WorkPhone = string.IsNullOrWhiteSpace(WorkPhone) ? null : WorkPhone.Trim();
        FatherName = string.IsNullOrWhiteSpace(FatherName) ? null : FatherName.Trim();
        NationalCode = string.IsNullOrWhiteSpace(NationalCode) ? null : NationalCode.Trim();
        MobilePhone = string.IsNullOrWhiteSpace(MobilePhone) ? null : MobilePhone.Trim();
        HomePhone = string.IsNullOrWhiteSpace(HomePhone) ? null : HomePhone.Trim();
        PersonalEmail = string.IsNullOrWhiteSpace(PersonalEmail) ? null : PersonalEmail.Trim();
        HomeAddress = string.IsNullOrWhiteSpace(HomeAddress) ? null : HomeAddress.Trim();
        EmploymentType = string.IsNullOrWhiteSpace(EmploymentType) ? null : EmploymentType.Trim();
        Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();

        if (FirstName.Length is < 1 or > 80 || LastName.Length is < 1 or > 80
            || !Regex.IsMatch(FirstName, @"^[\p{L}\p{M}\s\u200c-]+$")
            || !Regex.IsMatch(LastName, @"^[\p{L}\p{M}\s\u200c-]+$")
            || Department.Length > 100 || PositionTitle.Length > 100
            || WorkEmail?.Length > 160 || WorkPhone?.Length > 32 || Notes?.Length > 1000
            || !Enum.IsDefined(EmploymentStatus)
            || FatherName?.Length > 80 || NationalCode?.Length > 16
            || (NationalCode is not null && !Regex.IsMatch(NationalCode, "^[0-9]{10}$"))
            || (MobilePhone is not null && !Regex.IsMatch(MobilePhone, "^[0-9]{8,15}$"))
            || (HomePhone is not null && !Regex.IsMatch(HomePhone, "^[0-9]{6,15}$"))
            || (WorkPhone is not null && !Regex.IsMatch(WorkPhone, "^[0-9]{6,15}$"))
            || PersonalEmail?.Length > 160 || HomeAddress?.Length > 1024 || EmploymentType?.Length > 80
            || (FatherName is not null && !Regex.IsMatch(FatherName, @"^[\\p{L}\\p{M}\\s-]+$")))
        {
            ModelState.AddModelError(string.Empty, "اطلاعات واردشده معتبر نیست یا از طول مجاز بیشتر است.");
            await LoadAsync();
            return Page();
        }

        if (EditId > 0)
        {
            var entity = await db.Personnel.SingleOrDefaultAsync(x => x.Id == EditId);
            if (entity is null) return NotFound();

            // Employee number is immutable after assignment; never trust a posted value.
            entity.FirstName = FirstName;
            entity.LastName = LastName;
            entity.FatherName = FatherName;
            entity.NationalCode = NationalCode;
            entity.BirthDate = BirthDate;
            entity.MobilePhone = MobilePhone;
            entity.HomePhone = HomePhone;
            entity.PersonalEmail = PersonalEmail;
            entity.HomeAddress = HomeAddress;
            entity.EmploymentType = EmploymentType;
            entity.EmploymentStatusConfirmed = EmploymentStatusConfirmed;
            entity.Department = Department;
            entity.PositionTitle = PositionTitle;
            entity.EmploymentStatus = EmploymentStatus;
            entity.HireDate = HireDate;
            entity.WorkEmail = WorkEmail;
            entity.WorkPhone = WorkPhone;
            entity.Notes = Notes;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return RedirectToPage(new { edit = entity.Id });
        }

        // The identity key is monotonic and never recycled. Generate the permanent
        // human-readable employee number from it inside one database transaction.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var created = new PersonnelRecord
        {
            CompanyId = companyId,
            EmployeeNumber = NewNumberPlaceholderPrefix + Guid.NewGuid().ToString("N"),
            FirstName = FirstName,
            LastName = LastName,
            FatherName = FatherName,
            NationalCode = NationalCode,
            BirthDate = BirthDate,
            MobilePhone = MobilePhone,
            HomePhone = HomePhone,
            PersonalEmail = PersonalEmail,
            HomeAddress = HomeAddress,
            EmploymentType = EmploymentType,
            EmploymentStatusConfirmed = true,
            Department = Department,
            PositionTitle = PositionTitle,
            EmploymentStatus = EmploymentStatus,
            HireDate = HireDate,
            WorkEmail = WorkEmail,
            WorkPhone = WorkPhone,
            Notes = Notes,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };
        db.Personnel.Add(created);
        await db.SaveChangesAsync();
        created.EmployeeNumber = FormatEmployeeNumber(companyId, created.Id);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        if (Photo is not null)
            return await OnPostUploadPhotoAsync(created.Id);
        return RedirectToPage(new { edit = created.Id });
    }

    public async Task<IActionResult> OnPostUploadPhotoAsync(int id)
    {
        var role = await GetCompanyRoleAsync();
        if (!IsSuperAdmin && !IsManager(role)) return Forbid();
        if (db.CurrentCompanyId is null) return Forbid();

        var person = await db.Personnel.SingleOrDefaultAsync(x => x.Id == id);
        if (person is null) return NotFound();

        if (Photo is null || Photo.Length is <= 0 or > MaxPhotoBytes)
        {
            TempData["PersonnelPhotoMessage"] = "تصویر انتخاب نشده یا حجم آن بیش از ۲ مگابایت است.";
            return RedirectToPage(new { edit = id });
        }

        await using var input = Photo.OpenReadStream();
        var header = new byte[12];
        var read = await input.ReadAsync(header);
        var (extension, _) = DetectImage(header, read);
        if (extension is null)
        {
            TempData["PersonnelPhotoMessage"] = "فایل انتخابی تصویر معتبر JPEG، PNG یا WebP نیست.";
            return RedirectToPage(new { edit = id });
        }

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
        if (System.IO.File.Exists(referencePath)) oldName = (await System.IO.File.ReadAllTextAsync(referencePath)).Trim();
        var temporaryReference = referencePath + ".tmp";
        await System.IO.File.WriteAllTextAsync(temporaryReference, newName);
        System.IO.File.Move(temporaryReference, referencePath, true);
        if (!string.IsNullOrWhiteSpace(oldName) && StoredPhotoName.IsMatch(oldName))
        {
            var oldPath = Path.Combine(PhotoFolder, oldName);
            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
        }

        TempData["PersonnelPhotoMessage"] = "تصویر پرسنلی با موفقیت ثبت شد.";
        return RedirectToPage(new { edit = id });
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
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
        Response.Headers["Cache-Control"] = "private, no-store";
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
