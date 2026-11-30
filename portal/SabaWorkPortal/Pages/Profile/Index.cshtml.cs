using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Models;
using SabaWorkPortal.Data;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Pages.Profile;

[Authorize]
public sealed class IndexModel(UserManager<PortalUser> userManager, IWebHostEnvironment environment, PortalDbContext db) : PageModel
{
    [BindProperty] public string DisplayName { get; set; } = "";
    [BindProperty] public string Department { get; set; } = "";
    [BindProperty] public string PhoneNumber { get; set; } = "";
    [BindProperty] public IFormFile? Photo { get; set; }
    [BindProperty] public bool RemovePhoto { get; set; }
    public string? CurrentPhoto { get; private set; }
    public string? Message { get; private set; }
    public IReadOnlyList<RecentRequest> RecentRequests { get; private set; } = [];
    public int RequestCount { get; private set; }
    public int OpenRequestCount { get; private set; }
    public sealed record RecentRequest(string Code, string Subject, TicketStatus Status, DateTime CreatedAt);

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadAsync();
        await LoadActivityAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        DisplayName = (DisplayName ?? "").Trim();
        Department = (Department ?? "").Trim();
        PhoneNumber = (PhoneNumber ?? "").Trim();

        if (DisplayName.Length is < 2 or > 80)
            ModelState.AddModelError(nameof(DisplayName), "نام نمایشی باید بین ۲ تا ۸۰ نویسه باشد.");
        if (Department.Length > 100)
            ModelState.AddModelError(nameof(Department), "نام واحد حداکثر ۱۰۰ نویسه است.");
        if (PhoneNumber.Length > 32)
            ModelState.AddModelError(nameof(PhoneNumber), "شماره تماس بیش از حد طولانی است.");
        if (Photo is { Length: > 2_097_152 })
            ModelState.AddModelError(nameof(Photo), "حجم عکس باید کمتر از ۲ مگابایت باشد.");

        if (Photo is { Length: > 0 } && !await IsAllowedImageAsync(Photo))
            ModelState.AddModelError(nameof(Photo), "فقط تصاویر معتبر JPG، PNG یا WEBP مجاز هستند.");

        if (!ModelState.IsValid)
        {
            CurrentPhoto = user.ProfilePhotoPath;
            await LoadActivityAsync();
            return Page();
        }

        string? newPhotoPath = null;
        if (Photo is { Length: > 0 })
        {
            var folder = Path.Combine(environment.WebRootPath, "uploads", "profiles");
            Directory.CreateDirectory(folder);
            var ext = Path.GetExtension(Photo.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(folder, fileName);
            await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await Photo.CopyToAsync(stream);
            newPhotoPath = $"/uploads/profiles/{fileName}";
        }

        var oldPhotoPath = user.ProfilePhotoPath;
        user.DisplayName = DisplayName;
        user.Department = Department;
        user.PhoneNumber = string.IsNullOrWhiteSpace(PhoneNumber) ? null : PhoneNumber;
        if (newPhotoPath is not null)
            user.ProfilePhotoPath = newPhotoPath;
        else if (RemovePhoto)
            user.ProfilePhotoPath = null;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            if (newPhotoPath is not null) DeleteLocalPhoto(newPhotoPath);
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            CurrentPhoto = user.ProfilePhotoPath;
            await LoadActivityAsync();
            return Page();
        }

        if ((newPhotoPath is not null || RemovePhoto) && oldPhotoPath != newPhotoPath)
            DeleteLocalPhoto(oldPhotoPath);

        Message = "پروفایل با موفقیت به‌روزرسانی شد.";
        CurrentPhoto = user.ProfilePhotoPath;
        await LoadActivityAsync();
        return Page();
    }

    private async Task LoadAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return;
        DisplayName = user.DisplayName;
        Department = user.Department;
        PhoneNumber = user.PhoneNumber ?? "";
        CurrentPhoto = user.ProfilePhotoPath;
    }


    private async Task LoadActivityAsync()
    {
        // ServiceRequest query filter limits results to the validated active company.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return;
        var query = db.ServiceRequests.AsNoTracking().Where(x => x.RequesterId == userId);
        RequestCount = await query.CountAsync();
        OpenRequestCount = await query.CountAsync(x => x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته);
        RecentRequests = await query.OrderByDescending(x => x.CreatedAt).Take(5)
            .Select(x => new RecentRequest(x.TicketCode, x.Subject, x.Status, x.CreatedAt)).ToListAsync();
    }

    private static async Task<bool> IsAllowedImageAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not ".jpg" and not ".jpeg" and not ".png" and not ".webp") return false;
        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAsync(header);
        if (ext is ".jpg" or ".jpeg")
            return read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        if (ext == ".png")
            return read >= 8 && header.Take(8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        return ext == ".webp" && read >= 12
            && header.Take(4).SequenceEqual(new byte[] { 0x52, 0x49, 0x46, 0x46 })
            && header.Skip(8).Take(4).SequenceEqual(new byte[] { 0x57, 0x45, 0x42, 0x50 });
    }

    private void DeleteLocalPhoto(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.StartsWith("/uploads/profiles/", StringComparison.Ordinal))
            return;
        var fileName = Path.GetFileName(relativePath);
        if (string.IsNullOrWhiteSpace(fileName)) return;
        var target = Path.Combine(environment.WebRootPath, "uploads", "profiles", fileName);
        if (System.IO.File.Exists(target)) System.IO.File.Delete(target);
    }
}
