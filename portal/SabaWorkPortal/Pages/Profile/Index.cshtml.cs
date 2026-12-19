using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using SabaWorkPortal.Services;
using SabaWorkPortal.Models;
using SabaWorkPortal.Data;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Pages.Profile;

[Authorize]
public sealed class IndexModel(UserManager<PortalUser> userManager, SignInManager<PortalUser> signInManager, PortalDbContext db, ISmsSender sms) : PageModel
{
    [BindProperty] public string DisplayName { get; set; } = "";
    [BindProperty] public string CurrentPassword { get; set; } = "";
    [BindProperty] public string NewPassword { get; set; } = "";
    [BindProperty] public string ConfirmNewPassword { get; set; } = "";
    [BindProperty] public string? Department { get; set; } = "";
    [BindProperty] public string? PhoneNumber { get; set; } = "";
    [BindProperty] public string PhoneVerificationCode { get; set; } = "";
    public bool PhoneNumberConfirmed { get; private set; }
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
        // Ignore validation metadata for controls that belong to other forms on this page.
        RemoveModelStateEntries(nameof(CurrentPassword), nameof(NewPassword), nameof(ConfirmNewPassword), nameof(PhoneVerificationCode));
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        DisplayName = (DisplayName ?? "").Trim();
        Department = (Department ?? "").Trim();
        PhoneNumber = NormalizeIranianMobile(PhoneNumber) ?? (PhoneNumber ?? "").Trim();

        if (DisplayName.Length is < 2 or > 80)
            ModelState.AddModelError(nameof(DisplayName), "نام نمایشی باید بین ۲ تا ۸۰ نویسه باشد.");
        if (Department.Length > 100)
            ModelState.AddModelError(nameof(Department), "نام واحد حداکثر ۱۰۰ نویسه است.");
        if (PhoneNumber.Length > 32 || (!string.IsNullOrWhiteSpace(PhoneNumber) && NormalizeIranianMobile(PhoneNumber) is null))
            ModelState.AddModelError(nameof(PhoneNumber), "شماره موبایل باید به‌صورت 09xxxxxxxxx یا +989xxxxxxxxx وارد شود.");

        if (!ModelState.IsValid)
        {
            await LoadAsync();
            await LoadActivityAsync();
            return Page();
        }

        user.DisplayName = DisplayName;
        user.Department = Department;
        var normalizedPhone = string.IsNullOrWhiteSpace(PhoneNumber) ? null : NormalizeIranianMobile(PhoneNumber);
        if (!string.Equals(user.PhoneNumber, normalizedPhone, StringComparison.Ordinal))
            user.PhoneNumberConfirmed = false;
        user.PhoneNumber = normalizedPhone;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            await LoadAsync();
            await LoadActivityAsync();
            return Page();
        }

        Message = "اطلاعات پروفایل با موفقیت به‌روزرسانی شد.";
        await LoadAsync();
        await LoadActivityAsync();
        return Page();
    }

    // Profile photo maintenance is intentionally isolated from password management and
    // from the personal-details form. It never invokes password APIs or validates passwords.
    public async Task<IActionResult> OnPostUploadPhotoAsync()
    {
        // A photo submission must not validate profile details, password, or phone verification fields.
        RemoveModelStateEntries(nameof(DisplayName), nameof(CurrentPassword), nameof(NewPassword), nameof(ConfirmNewPassword), nameof(Department), nameof(PhoneNumber), nameof(PhoneVerificationCode));
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (Photo is { Length: > 2_097_152 })
            ModelState.AddModelError(nameof(Photo), "حجم عکس باید کمتر از ۲ مگابایت باشد.");
        if (Photo is { Length: > 0 } && !await IsAllowedImageAsync(Photo))
            ModelState.AddModelError(nameof(Photo), "فقط تصاویر معتبر JPG، PNG یا WEBP مجاز هستند.");
        if (Photo is not { Length: > 0 } && !RemovePhoto)
            ModelState.AddModelError(nameof(Photo), "ابتدا یک عکس انتخاب کنید.");

        if (!ModelState.IsValid)
        {
            await LoadAsync();
            await LoadActivityAsync();
            return Page();
        }

        string? newPhotoPath = null;
        if (Photo is { Length: > 0 })
        {
            var folder = PortalPersistentStorage.ProfilePhotos;
            Directory.CreateDirectory(folder);
            var ext = Path.GetExtension(Photo.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(folder, fileName);
            await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await Photo.CopyToAsync(stream);
            newPhotoPath = $"/uploads/profiles/{fileName}";
        }

        var oldPhotoPath = user.ProfilePhotoPath;
        user.ProfilePhotoPath = newPhotoPath ?? (RemovePhoto ? null : oldPhotoPath);
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            if (newPhotoPath is not null) DeleteLocalPhoto(newPhotoPath);
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            await LoadAsync();
            await LoadActivityAsync();
            return Page();
        }

        if ((newPhotoPath is not null || RemovePhoto) && !string.Equals(oldPhotoPath, user.ProfilePhotoPath, StringComparison.Ordinal))
            DeleteLocalPhoto(oldPhotoPath);

        Message = RemovePhoto && newPhotoPath is null
            ? "تصویر پروفایل حذف شد."
            : "تصویر پروفایل با موفقیت ذخیره شد.";
        await LoadAsync();
        await LoadActivityAsync();
        return Page();
    }

    [EnableRateLimiting("AccountRecovery")]
    public async Task<IActionResult> OnPostChangePasswordAsync(CancellationToken cancellationToken)
    {
        // Password changes validate only password fields, not the other profile forms.
        RemoveModelStateEntries(nameof(DisplayName), nameof(Department), nameof(PhoneNumber), nameof(PhoneVerificationCode));
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        var user = await userManager.GetUserAsync(User);
        var companyId = db.CurrentCompanyId;
        if (user is null) return Challenge();
        if (companyId is null) return Forbid();

        if (!await userManager.HasPasswordAsync(user))
        {
            ModelState.AddModelError(string.Empty, "این حساب گذرواژه محلی ندارد؛ اگر ورود شما از طریق Active Directory است، گذرواژه باید در دامنه تغییر کند.");
            await LoadAsync();
            await LoadActivityAsync();
            return Page();
        }

        if (string.IsNullOrWhiteSpace(CurrentPassword) || string.IsNullOrWhiteSpace(NewPassword))
            ModelState.AddModelError(string.Empty, "گذرواژه فعلی و گذرواژه جدید را وارد کنید.");
        if (!string.Equals(NewPassword, ConfirmNewPassword, StringComparison.Ordinal))
            ModelState.AddModelError(nameof(ConfirmNewPassword), "تکرار گذرواژه جدید با آن مطابقت ندارد.");

        if (!ModelState.IsValid)
        {
            await LoadAsync();
            await LoadActivityAsync();
            return Page();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await userManager.ChangePasswordAsync(user, CurrentPassword, NewPassword);
        if (!result.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ActivityLogs.Add(new PortalActivityLog
            {
                CompanyId = companyId.Value,
                UserId = user.Id,
                ActionKey = "security.password.self_change.failed",
                Description = $"Self-service password change failed; codes={string.Join(",", result.Errors.Select(x => x.Code))}; ip={HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
                EntityType = "PortalUser",
                EntityId = user.Id,
                OccurredAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            await LoadAsync();
            await LoadActivityAsync();
            return Page();
        }

        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId.Value,
            UserId = user.Id,
            ActionKey = "security.password.self_change.succeeded",
            Description = $"Self-service password change succeeded; ip={HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
            EntityType = "PortalUser",
            EntityId = user.Id,
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await signInManager.RefreshSignInAsync(user);

        CurrentPassword = NewPassword = ConfirmNewPassword = "";
        Message = "گذرواژه با موفقیت تغییر کرد.";
        ModelState.Clear();
        await LoadAsync();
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
        PhoneNumberConfirmed = user.PhoneNumberConfirmed;
        CurrentPhoto = user.ProfilePhotoPath;
    }



    [EnableRateLimiting("AccountRecovery")]
    public async Task<IActionResult> OnPostSendPhoneVerificationAsync(CancellationToken cancellationToken)
    {
        RemoveModelStateEntries(nameof(DisplayName), nameof(CurrentPassword), nameof(NewPassword), nameof(ConfirmNewPassword), nameof(PhoneVerificationCode));
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        var normalized = NormalizeIranianMobile(PhoneNumber);
        if (normalized is null)
        {
            ModelState.AddModelError(nameof(PhoneNumber), "شماره موبایل معتبر ایران وارد کنید.");
            await LoadAsync(); await LoadActivityAsync(); return Page();
        }
        if (user.PhoneNumberConfirmed && string.Equals(user.PhoneNumber, normalized, StringComparison.Ordinal))
        {
            Message = "این شماره موبایل قبلاً تأیید شده است.";
            await LoadAsync(); await LoadActivityAsync(); return Page();
        }
        if (!string.Equals(user.PhoneNumber, normalized, StringComparison.Ordinal))
        {
            user.PhoneNumber = normalized;
            user.PhoneNumberConfirmed = false;
            var update = await userManager.UpdateAsync(user);
            if (!update.Succeeded)
            {
                foreach (var error in update.Errors) ModelState.AddModelError(string.Empty, error.Description);
                await LoadAsync(); await LoadActivityAsync(); return Page();
            }
        }
        try
        {
            var code = await userManager.GenerateChangePhoneNumberTokenAsync(user, normalized);
            await sms.SendAsync(normalized, $"صبا ظرف آسیا: کد تأیید شماره موبایل شما {code} است. این کد را در اختیار دیگران قرار ندهید.", cancellationToken);
            Message = "کد تأیید به شماره موبایل ارسال شد؛ پس از دریافت، آن را در بخش تأیید وارد کنید.";
        }
        catch
        {
            Message = "ارسال کد تأیید انجام نشد. سرویس پیامک یا تنظیمات شماره ارسال را بررسی کنید.";
        }
        await LoadAsync(); await LoadActivityAsync(); return Page();
    }

    [EnableRateLimiting("AccountRecovery")]
    public async Task<IActionResult> OnPostConfirmPhoneVerificationAsync(CancellationToken cancellationToken)
    {
        RemoveModelStateEntries(nameof(DisplayName), nameof(CurrentPassword), nameof(NewPassword), nameof(ConfirmNewPassword), nameof(Department));
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        var normalized = NormalizeIranianMobile(PhoneNumber);
        var code = (PhoneVerificationCode ?? "").Trim();
        if (normalized is null || string.IsNullOrWhiteSpace(code) || code.Length > 12)
        {
            ModelState.AddModelError(string.Empty, "شماره موبایل یا کد تأیید معتبر نیست.");
            await LoadAsync(); await LoadActivityAsync(); return Page();
        }
        var result = await userManager.ChangePhoneNumberAsync(user, normalized, code);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "کد تأیید نادرست یا منقضی شده است.");
            await LoadAsync(); await LoadActivityAsync(); return Page();
        }
        Message = "شماره موبایل با موفقیت تأیید شد؛ اکنون برای بازیابی گذرواژه قابل استفاده است.";
        await LoadAsync(); await LoadActivityAsync(); return Page();
    }

    private void RemoveModelStateEntries(params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
            ModelState.Remove(propertyName);
    }

    private static string? NormalizeIranianMobile(string? mobile)
    {
        var value = (mobile ?? "").Trim()
            .Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3').Replace('۴','4')
            .Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9')
            .Replace('٠','0').Replace('١','1').Replace('٢','2').Replace('٣','3').Replace('٤','4')
            .Replace('٥','5').Replace('٦','6').Replace('٧','7').Replace('٨','8').Replace('٩','9');
        value = new string(value.Where(char.IsDigit).ToArray());
        if (value.StartsWith("0098")) value = "0" + value[4..];
        else if (value.StartsWith("98") && value.Length == 12) value = "0" + value[2..];
        else if (value.StartsWith("9") && value.Length == 10) value = "0" + value;
        return value.Length == 11 && value.StartsWith("09") && value.All(char.IsDigit) ? value : null;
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
        var target = Path.Combine(PortalPersistentStorage.ProfilePhotos, fileName);
        if (System.IO.File.Exists(target)) System.IO.File.Delete(target);
    }
}
