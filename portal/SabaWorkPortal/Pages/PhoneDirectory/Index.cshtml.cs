using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.PhoneDirectory;

[Authorize]
public sealed class IndexModel(PortalDbContext db, IWebHostEnvironment environment) : PageModel
{
    [BindProperty, Required, StringLength(160)]
    public string FullName { get; set; } = "";
    [BindProperty, StringLength(160)] public string? Organization { get; set; }
    [BindProperty, StringLength(120)] public string? Department { get; set; }
    [BindProperty, StringLength(120)] public string? Position { get; set; }
    [BindProperty, StringLength(40)] public string? WorkPhone { get; set; }
    [BindProperty, StringLength(40)] public string? MobilePhone { get; set; }
    [BindProperty, EmailAddress, StringLength(254)] public string? Email { get; set; }
    [BindProperty, Url, StringLength(300)] public string? WebsiteUrl { get; set; }
    [BindProperty, StringLength(2000)] public string? Notes { get; set; }
    [BindProperty] public int? ContactId { get; set; }
    [BindProperty] public IFormFile? PhotoFile { get; set; }

    public IReadOnlyList<PersonalDirectoryContact> Contacts { get; private set; } = [];
    public PersonalDirectoryContact? Editing { get; private set; }
    public string SearchTerm { get; private set; } = "";
    public int TotalCount { get; private set; }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private int? CurrentCompanyId => db.CurrentCompanyId;

    public async Task<IActionResult> OnGetAsync(string? q, int? editId)
    {
        if (CurrentCompanyId is null || string.IsNullOrWhiteSpace(CurrentUserId)) return Forbid();
        SearchTerm = (q ?? "").Trim();
        var query = db.PersonalDirectoryContacts.AsNoTracking()
            .Where(x => x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId);
        if (SearchTerm.Length > 0)
            query = query.Where(x => x.FullName.Contains(SearchTerm)
                || (x.Organization != null && x.Organization.Contains(SearchTerm))
                || (x.Department != null && x.Department.Contains(SearchTerm))
                || (x.Position != null && x.Position.Contains(SearchTerm))
                || (x.WorkPhone != null && x.WorkPhone.Contains(SearchTerm))
                || (x.MobilePhone != null && x.MobilePhone.Contains(SearchTerm))
                || (x.Email != null && x.Email.Contains(SearchTerm))
                || (x.WebsiteUrl != null && x.WebsiteUrl.Contains(SearchTerm)));
        TotalCount = await query.CountAsync();
        Contacts = await query.OrderBy(x => x.FullName).Take(500).ToListAsync();
        if (editId is not null)
        {
            Editing = await db.PersonalDirectoryContacts.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == editId && x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId);
            if (Editing is null) return NotFound();
            FullName = Editing.FullName; Organization = Editing.Organization; Department = Editing.Department;
            Position = Editing.Position; WorkPhone = Editing.WorkPhone; MobilePhone = Editing.MobilePhone;
            Email = Editing.Email; WebsiteUrl = Editing.WebsiteUrl; Notes = Editing.Notes; ContactId = Editing.Id;
        }
        ViewData["Title"] = "دفتر تلفن من";
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (CurrentCompanyId is null || string.IsNullOrWhiteSpace(CurrentUserId)) return Forbid();
        if (!string.IsNullOrWhiteSpace(WebsiteUrl) &&
            (!Uri.TryCreate(WebsiteUrl.Trim(), UriKind.Absolute, out var website) ||
             (website.Scheme != Uri.UriSchemeHttps && website.Scheme != Uri.UriSchemeHttp)))
            ModelState.AddModelError(nameof(WebsiteUrl), "آدرس وب‌سایت باید با http یا https شروع شود.");

        var work = NormalizePhone(WorkPhone);
        var mobile = NormalizePhone(MobilePhone);
        if (work is not null && mobile is not null && work == mobile)
            ModelState.AddModelError(nameof(MobilePhone), "شماره تلفن ثابت و همراه یک مخاطب نمی‌تواند تکراری باشد.");

        var existingPhones = await db.PersonalDirectoryContacts.AsNoTracking()
            .Where(x => x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId
                && (ContactId == null || x.Id != ContactId.Value))
            .Select(x => new { x.WorkPhone, x.MobilePhone }).ToListAsync();
        var duplicate = existingPhones.Any(x =>
            (work is not null && (NormalizePhone(x.WorkPhone) == work || NormalizePhone(x.MobilePhone) == work)) ||
            (mobile is not null && (NormalizePhone(x.WorkPhone) == mobile || NormalizePhone(x.MobilePhone) == mobile)));
        if (duplicate) ModelState.AddModelError(nameof(WorkPhone), "این شماره تلفن قبلاً در دفتر تلفن شما ثبت شده است و شماره تکراری پذیرفته نمی‌شود.");

        if (PhotoFile is not null && PhotoFile.Length > 1024 * 1024)
            ModelState.AddModelError(nameof(PhotoFile), "حجم تصویر نباید بیشتر از یک مگابایت باشد.");
        if (PhotoFile is not null && !await IsSupportedImageAsync(PhotoFile))
            ModelState.AddModelError(nameof(PhotoFile), "فقط تصویر معتبر JPG، PNG یا WEBP پذیرفته می‌شود.");

        if (!ModelState.IsValid)
        {
            await LoadContactsAsync();
            if (ContactId is int editId)
                Editing = await db.PersonalDirectoryContacts.AsNoTracking().SingleOrDefaultAsync(x =>
                    x.Id == editId && x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId);
            ViewData["Title"] = "دفتر تلفن من";
            return Page();
        }

        PersonalDirectoryContact contact;
        if (ContactId is int id)
        {
            contact = await db.PersonalDirectoryContacts.SingleOrDefaultAsync(x =>
                x.Id == id && x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId) ?? null!;
            if (contact is null) return NotFound();
        }
        else
        {
            contact = new() { CompanyId = CurrentCompanyId.Value, OwnerUserId = CurrentUserId, CreatedAtUtc = DateTime.UtcNow };
            db.PersonalDirectoryContacts.Add(contact);
        }

        contact.FullName = FullName.Trim(); contact.Organization = Clean(Organization);
        contact.Department = Clean(Department); contact.Position = Clean(Position);
        contact.WorkPhone = Clean(WorkPhone); contact.MobilePhone = Clean(MobilePhone);
        contact.Email = Clean(Email)?.ToLowerInvariant();
        contact.WebsiteUrl = Clean(WebsiteUrl); contact.Notes = Clean(Notes);
        if (PhotoFile is not null)
        {
            var oldPath = contact.PhotoStoragePath;
            contact.PhotoStoragePath = await SavePhotoAsync(PhotoFile, CurrentCompanyId.Value);
            DeleteStoredPhoto(oldPath);
        }
        contact.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["DirectoryMessage"] = ContactId is null ? "مخاطب به دفتر شخصی شما اضافه شد." : "مخاطب به‌روزرسانی شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetPhotoAsync(int id)
    {
        if (CurrentCompanyId is null || string.IsNullOrWhiteSpace(CurrentUserId)) return Forbid();
        var contact = await db.PersonalDirectoryContacts.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == id && x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId);
        if (contact?.PhotoStoragePath is null) return NotFound();
        var path = Path.GetFullPath(Path.Combine(environment.ContentRootPath, contact.PhotoStoragePath));
        var root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "DirectoryPhotos"));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(path))
            return NotFound();
        var ext = Path.GetExtension(path).ToLowerInvariant();
        var contentType = ext switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
        return PhysicalFile(path, contentType, enableRangeProcessing: true);
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        if (CurrentCompanyId is null || string.IsNullOrWhiteSpace(CurrentUserId)) return Forbid();
        if (ContactId is not int id) return BadRequest();
        var contact = await db.PersonalDirectoryContacts.SingleOrDefaultAsync(x =>
            x.Id == id && x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId);
        if (contact is null) return NotFound();
        DeleteStoredPhoto(contact.PhotoStoragePath);
        db.PersonalDirectoryContacts.Remove(contact);
        await db.SaveChangesAsync();
        TempData["DirectoryMessage"] = "مخاطب از دفتر شخصی شما حذف شد.";
        return RedirectToPage();
    }

    private async Task LoadContactsAsync()
    {
        Contacts = await db.PersonalDirectoryContacts.AsNoTracking()
            .Where(x => x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId)
            .OrderBy(x => x.FullName).Take(500).ToListAsync();
        TotalCount = Contacts.Count;
    }

    private async Task<string> SavePhotoAsync(IFormFile file, int companyId)
    {
        var ext = Path.GetExtension(Path.GetFileName(file.FileName)).ToLowerInvariant();
        var folder = Path.Combine(environment.ContentRootPath, "App_Data", "DirectoryPhotos", companyId.ToString());
        Directory.CreateDirectory(folder);
        var name = Guid.NewGuid().ToString("N") + ext;
        await using var stream = System.IO.File.Create(Path.Combine(folder, name));
        await file.CopyToAsync(stream);
        return Path.Combine("App_Data", "DirectoryPhotos", companyId.ToString(), name);
    }

    private void DeleteStoredPhoto(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        var path = Path.GetFullPath(Path.Combine(environment.ContentRootPath, relativePath));
        var root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "DirectoryPhotos"));
        if (path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(path))
            System.IO.File.Delete(path);
    }

    private static async Task<bool> IsSupportedImageAsync(IFormFile file)
    {
        var ext = Path.GetExtension(Path.GetFileName(file.FileName)).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp") || file.Length is <= 0 or > 1024 * 1024) return false;
        var bytes = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(bytes);
        var png = read >= 8 && bytes.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var jpg = read >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff;
        var webp = read >= 12 && System.Text.Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF"
            && System.Text.Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP";
        return png || jpg || webp;
    }

    private static string? NormalizePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = new string(value.Trim().Select(ch => ch switch
        {
            >= '۰' and <= '۹' => (char)('0' + ch - '۰'),
            >= '٠' and <= '٩' => (char)('0' + ch - '٠'),
            _ => ch
        }).Where(char.IsDigit).ToArray());
        return normalized.Length == 0 ? null : normalized;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}