using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Admin;

[Authorize]
public sealed class BrandingModel(PortalDbContext db, ICompanyScope companyScope) : PageModel
{
    private int? CompanyId => companyScope.CompanyId;
    public bool HasLogo { get; private set; }
    public bool HasPortalLogo { get; private set; }
    public bool CanManagePortalLogo => User.IsInRole("SuperAdmin");
    public bool HasPromotionImage { get; private set; }
    public bool HasPromotionLogo { get; private set; }
    public bool HasPromotionProduct { get; private set; }
    [BindProperty] public IFormFile? PromotionImageFile { get; set; }
    [BindProperty] public IFormFile? PromotionLogoFile { get; set; }
    [BindProperty] public IFormFile? PromotionProductFile { get; set; }
    public string? Notice { get; private set; }
    [BindProperty] public IFormFile? LogoFile { get; set; }
    [BindProperty] public IFormFile? PortalLogoFile { get; set; }
    [BindProperty] public CompanyDocumentProfile Profile { get; set; } = new();

    private string DirectoryPath(int companyId) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "Branding", companyId.ToString());

    private string PortalDirectoryPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "Branding", "Portal");

    private string? FindPortalLogo()
    {
        var directory = PortalDirectoryPath();
        foreach (var extension in new[] { ".png", ".jpg", ".webp" })
        {
            var path = Path.Combine(directory, "portal-logo" + extension);
            if (System.IO.File.Exists(path)) return path;
        }
        return null;
    }
    private async Task<bool> CanManageAsync()
    {
        if (CompanyId is not int id || id <= 0) return false;
        if (User.IsInRole("SuperAdmin")) return true;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return false;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(x => x.CompanyId == id && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin");
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        HasLogo = FindLogo(CompanyId!.Value) is not null;
        HasPortalLogo = FindPortalLogo() is not null;
        HasPromotionImage = FindPromotionImage(CompanyId.Value) is not null;
        HasPromotionLogo = FindNamedPromotionAsset(CompanyId.Value, "promotion-logo") is not null;
        HasPromotionProduct = FindNamedPromotionAsset(CompanyId.Value, "promotion-product") is not null;
        Profile = await CompanyDocumentProfileStore.LoadAsync(CompanyId.Value);
        Notice = TempData["BrandingNotice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveProfileAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();
        if (CompanyId is not int companyId || companyId <= 0) return Forbid();

        var existingProfile = await CompanyDocumentProfileStore.LoadAsync(companyId, cancellationToken);
        Profile.PromotionEnabled = existingProfile.PromotionEnabled;
        Profile.PromotionTitle = existingProfile.PromotionTitle;
        Profile.PromotionMessage = existingProfile.PromotionMessage;
        Profile.PromotionLink = existingProfile.PromotionLink;
        Profile.PromotionLinkText = existingProfile.PromotionLinkText;
        Profile.SellerName = Clean(Profile.SellerName, 160);
        Profile.SellerAddress = Clean(Profile.SellerAddress, 500);
        Profile.SellerPhone = Clean(Profile.SellerPhone, 80);
        Profile.SellerEmail = Clean(Profile.SellerEmail, 160);
        Profile.SellerWebsite = Clean(Profile.SellerWebsite, 160);
        Profile.BankName = Clean(Profile.BankName, 120);
        Profile.AccountHolder = Clean(Profile.AccountHolder, 160);
        Profile.BankAccount = Clean(Profile.BankAccount, 160);
        Profile.PlaceOfSigning = Clean(Profile.PlaceOfSigning, 120);
        Profile.AcceptanceTerms = Clean(Profile.AcceptanceTerms, 2000);
        Profile.PromotionTitle = Clean(Profile.PromotionTitle, 120);
        Profile.PromotionMessage = Clean(Profile.PromotionMessage, 500);
        Profile.PromotionLinkText = Clean(Profile.PromotionLinkText, 80);
        Profile.PromotionLink = Clean(Profile.PromotionLink, 500);
        if (!string.IsNullOrWhiteSpace(Profile.PromotionLink) && !Uri.TryCreate(Profile.PromotionLink, UriKind.Absolute, out var promotionUri) && !Profile.PromotionLink.StartsWith("/", StringComparison.Ordinal))
            ModelState.AddModelError("Profile.PromotionLink", "پیوند باید نشانی معتبر یا مسیر داخلی باشد.");
        if (Uri.TryCreate(Profile.PromotionLink, UriKind.Absolute, out var absolutePromotionUri) && absolutePromotionUri.Scheme is not ("https" or "http"))
            ModelState.AddModelError("Profile.PromotionLink", "فقط پیوند HTTP یا HTTPS مجاز است.");

        if (!string.IsNullOrWhiteSpace(Profile.SellerEmail) &&
            !System.Net.Mail.MailAddress.TryCreate(Profile.SellerEmail, out _))
        {
            ModelState.AddModelError("Profile.SellerEmail", "نشانی ایمیل واردشده معتبر نیست.");
            HasLogo = FindLogo(companyId) is not null;
            return Page();
        }

        await CompanyDocumentProfileStore.SaveAsync(companyId, Profile, cancellationToken);
        TempData["BrandingNotice"] = "اطلاعات شرکت با موفقیت ذخیره شد.";
        return RedirectToPage();
    }


    public async Task<IActionResult> OnPostSavePromotionAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();
        if (CompanyId is not int companyId || companyId <= 0) return Forbid();
        var existing = await CompanyDocumentProfileStore.LoadAsync(companyId, cancellationToken);
        existing.PromotionEnabled = Profile.PromotionEnabled;
        existing.PromotionTitle = Clean(Profile.PromotionTitle, 120);
        existing.PromotionMessage = Clean(Profile.PromotionMessage, 500);
        existing.PromotionLink = Clean(Profile.PromotionLink, 500);
        existing.PromotionLinkText = Clean(Profile.PromotionLinkText, 80);
        if (!string.IsNullOrWhiteSpace(existing.PromotionLink) &&
            !existing.PromotionLink.StartsWith("/", StringComparison.Ordinal) &&
            (!Uri.TryCreate(existing.PromotionLink, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")))
        {
            ModelState.AddModelError("Profile.PromotionLink", "پیوند باید نشانی داخلی یا نشانی معتبر با پروتکل HTTP/HTTPS باشد.");
            HasLogo = FindLogo(companyId) is not null;
            Profile = existing;
            return Page();
        }
        if (existing.PromotionLink.StartsWith("//", StringComparison.Ordinal))
        {
            ModelState.AddModelError("Profile.PromotionLink", "پیوندهای نسبی دوخطی مجاز نیستند.");
            HasLogo = FindLogo(companyId) is not null;
            Profile = existing;
            return Page();
        }
        await CompanyDocumentProfileStore.SaveAsync(companyId, existing, cancellationToken);
        TempData["BrandingNotice"] = "تنظیمات تبلیغات با موفقیت ذخیره شد.";
        return RedirectToPage();
    }
    private static string Clean(string? value, int max)
    {
        var cleaned = (value ?? "").Trim();
        return cleaned.Length <= max ? cleaned : cleaned[..max];
    }

    public IActionResult OnGetLogo()
    {
        if (CompanyId is not int id || id <= 0) return NotFound();
        var path = FindLogo(id);
        if (path is null) return NotFound();
        Response.Headers.CacheControl = "private, max-age=300";
        return PhysicalFile(path, ContentType(path));
    }

    public IActionResult OnGetPortalLogo()
    {
        var path = FindPortalLogo();
        if (path is null) return NotFound();
        Response.Headers.CacheControl = "public, max-age=300";
        return PhysicalFile(path, ContentType(path));
    }

    public async Task<IActionResult> OnPostUploadPortalLogoAsync(CancellationToken cancellationToken)
    {
        if (!CanManagePortalLogo) return Forbid();
        if (PortalLogoFile is null || PortalLogoFile.Length is <= 0 or > 5 * 1024 * 1024)
        {
            ModelState.AddModelError(nameof(PortalLogoFile), "\u0641\u0627\u06cc\u0644 \u0644\u0648\u06af\u0648 \u0628\u0627\u06cc\u062f \u062d\u062f\u0627\u06a9\u062b\u0631 \u06f5 \u0645\u06af\u0627\u0628\u0627\u06cc\u062a \u0628\u0627\u0634\u062f.");
            HasPortalLogo = FindPortalLogo() is not null;
            return Page();
        }

        await using var input = new MemoryStream();
        await PortalLogoFile.CopyToAsync(input, cancellationToken);
        var bytes = input.ToArray();
        var extension = DetectExtension(bytes);
        if (extension is null)
        {
            ModelState.AddModelError(nameof(PortalLogoFile), "\u0641\u0642\u0637 \u0641\u0627\u06cc\u0644 PNG\u060c JPG \u06cc\u0627 WebP \u0645\u0639\u062a\u0628\u0631 \u067e\u0630\u06cc\u0631\u0641\u062a\u0647 \u0645\u06cc\u200c\u0634\u0648\u062f.");
            HasPortalLogo = FindPortalLogo() is not null;
            return Page();
        }

        var directory = PortalDirectoryPath();
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, "portal-logo-" + Guid.NewGuid().ToString("N") + ".tmp");
        var destination = Path.Combine(directory, "portal-logo" + extension);
        try
        {
            await System.IO.File.WriteAllBytesAsync(temporary, bytes, cancellationToken);
            System.IO.File.Move(temporary, destination, true);
            foreach (var old in Directory.GetFiles(directory, "portal-logo.*"))
                if (!old.Equals(destination, StringComparison.OrdinalIgnoreCase)) System.IO.File.Delete(old);
        }
        finally { if (System.IO.File.Exists(temporary)) System.IO.File.Delete(temporary); }

        TempData["BrandingNotice"] = "\u0644\u0648\u06af\u0648\u06cc \u0627\u0635\u0644\u06cc \u067e\u0648\u0631\u062a\u0627\u0644 \u0628\u0627 \u0645\u0648\u0641\u0642\u06cc\u062a \u062c\u0627\u06cc\u06af\u0632\u06cc\u0646 \u0634\u062f.";
        return RedirectToPage();
    }

    public IActionResult OnPostRemovePortalLogo()
    {
        if (!CanManagePortalLogo) return Forbid();
        var path = FindPortalLogo();
        if (path is not null) System.IO.File.Delete(path);
        TempData["BrandingNotice"] = "\u0644\u0648\u06af\u0648\u06cc \u067e\u0648\u0631\u062a\u0627\u0644 \u062d\u0630\u0641 \u0634\u062f.";
        return RedirectToPage();
    }
    public IActionResult OnGetPromotionImage()
    {
        if (CompanyId is not int id || id <= 0) return NotFound();
        var path = FindPromotionImage(id);
        if (path is null) return NotFound();
        Response.Headers.CacheControl = "private, max-age=300";
        return PhysicalFile(path, ContentType(path));
    }

    public async Task<IActionResult> OnPostUploadPromotionImageAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();
        if (PromotionImageFile is null || PromotionImageFile.Length is <= 0 or > 5 * 1024 * 1024)
        {
            ModelState.AddModelError(nameof(PromotionImageFile), "انتخاب تصویر تبلیغ الزامی است و حجم آن نباید بیشتر از ۵ مگابایت باشد.");
            HasLogo = FindLogo(CompanyId!.Value) is not null;
            HasPromotionImage = FindPromotionImage(CompanyId.Value) is not null;
            Profile = await CompanyDocumentProfileStore.LoadAsync(CompanyId.Value, cancellationToken);
            return Page();
        }

        await using var input = new MemoryStream();
        await PromotionImageFile.CopyToAsync(input, cancellationToken);
        var bytes = input.ToArray();
        var extension = DetectExtension(bytes);
        if (extension is null)
        {
            ModelState.AddModelError(nameof(PromotionImageFile), "فقط تصویر واقعی PNG، JPG یا WebP مجاز است.");
            HasLogo = FindLogo(CompanyId!.Value) is not null;
            HasPromotionImage = FindPromotionImage(CompanyId.Value) is not null;
            Profile = await CompanyDocumentProfileStore.LoadAsync(CompanyId.Value, cancellationToken);
            return Page();
        }

        var directory = DirectoryPath(CompanyId!.Value);
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, "promotion-" + Guid.NewGuid().ToString("N") + ".tmp");
        var destination = Path.Combine(directory, "promotion" + extension);
        try
        {
            await System.IO.File.WriteAllBytesAsync(temporary, bytes, cancellationToken);
            System.IO.File.Move(temporary, destination, true);
            foreach (var old in Directory.GetFiles(directory, "promotion.*"))
                if (!old.Equals(destination, StringComparison.OrdinalIgnoreCase)) System.IO.File.Delete(old);
        }
        finally { if (System.IO.File.Exists(temporary)) System.IO.File.Delete(temporary); }

        TempData["BrandingNotice"] = "تصویر تبلیغ با موفقیت بارگذاری شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemovePromotionImageAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        var path = FindPromotionImage(CompanyId!.Value);
        if (path is not null) System.IO.File.Delete(path);
        TempData["BrandingNotice"] = "تصویر تبلیغ حذف شد.";
        return RedirectToPage();
    }
    public IActionResult OnGetPromotionLogo()
    {
        if (CompanyId is not int id || id <= 0) return NotFound();
        var path = FindNamedPromotionAsset(id, "promotion-logo");
        if (path is null) return NotFound();
        Response.Headers.CacheControl = "private, max-age=300";
        return PhysicalFile(path, ContentType(path));
    }

    public IActionResult OnGetPromotionProduct()
    {
        if (CompanyId is not int id || id <= 0) return NotFound();
        var path = FindNamedPromotionAsset(id, "promotion-product");
        if (path is null) return NotFound();
        Response.Headers.CacheControl = "private, max-age=300";
        return PhysicalFile(path, ContentType(path));
    }

    public Task<IActionResult> OnPostUploadPromotionLogoAsync(CancellationToken ct)
        => SavePromotionAssetAsync(PromotionLogoFile, "promotion-logo", "لوگوی تبلیغ‌دهنده", ct);

    public Task<IActionResult> OnPostUploadPromotionProductAsync(CancellationToken ct)
        => SavePromotionAssetAsync(PromotionProductFile, "promotion-product", "تصویر محصول تبلیغاتی", ct);

    public Task<IActionResult> OnPostRemovePromotionLogoAsync()
        => RemovePromotionAssetAsync("promotion-logo", "لوگوی تبلیغ‌دهنده");

    public Task<IActionResult> OnPostRemovePromotionProductAsync()
        => RemovePromotionAssetAsync("promotion-product", "تصویر محصول تبلیغاتی");

    private async Task<IActionResult> SavePromotionAssetAsync(IFormFile? file, string name, string label, CancellationToken ct)
    {
        if (!await CanManageAsync()) return Forbid();
        if (file is null || file.Length is <= 0 or > 5 * 1024 * 1024)
        {
            TempData["BrandingNotice"] = $"فایل {label} الزامی است و نباید بیش از ۵ مگابایت باشد.";
            return RedirectToPage();
        }
        await using var input = new MemoryStream();
        await file.CopyToAsync(input, ct);
        var bytes = input.ToArray();
        var extension = DetectExtension(bytes);
        if (extension is null)
        {
            TempData["BrandingNotice"] = $"فایل {label} باید تصویر واقعی PNG، JPG یا WebP باشد.";
            return RedirectToPage();
        }
        var directory = DirectoryPath(CompanyId!.Value);
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, name + "-" + Guid.NewGuid().ToString("N") + ".tmp");
        var destination = Path.Combine(directory, name + extension);
        try
        {
            await System.IO.File.WriteAllBytesAsync(temporary, bytes, ct);
            System.IO.File.Move(temporary, destination, true);
            foreach (var old in Directory.GetFiles(directory, name + ".*"))
                if (!old.Equals(destination, StringComparison.OrdinalIgnoreCase)) System.IO.File.Delete(old);
        }
        finally { if (System.IO.File.Exists(temporary)) System.IO.File.Delete(temporary); }
        TempData["BrandingNotice"] = $"فایل {label} با موفقیت ذخیره شد.";
        return RedirectToPage();
    }

    private async Task<IActionResult> RemovePromotionAssetAsync(string name, string label)
    {
        if (!await CanManageAsync()) return Forbid();
        var path = FindNamedPromotionAsset(CompanyId!.Value, name);
        if (path is not null) System.IO.File.Delete(path);
        TempData["BrandingNotice"] = $"فایل {label} حذف شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();
        if (LogoFile is null || LogoFile.Length is <= 0 or > 3 * 1024 * 1024)
        {
            ModelState.AddModelError(nameof(LogoFile), "انتخاب فایل لوگو الزامی است و حجم آن نباید بیشتر از ۳ مگابایت باشد.");
            HasLogo = FindLogo(CompanyId!.Value) is not null;
            return Page();
        }

        await using var input = new MemoryStream();
        await LogoFile.CopyToAsync(input, cancellationToken);
        var bytes = input.ToArray();
        var extension = DetectExtension(bytes);
        if (extension is null)
        {
            ModelState.AddModelError(nameof(LogoFile), "فقط فایل PNG، JPG یا WebP قابل بارگذاری است.");
            HasLogo = FindLogo(CompanyId!.Value) is not null;
            return Page();
        }

        var directory = DirectoryPath(CompanyId!.Value);
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, "logo-" + Guid.NewGuid().ToString("N") + ".tmp");
        var destination = Path.Combine(directory, "logo" + extension);
        try
        {
            await System.IO.File.WriteAllBytesAsync(temporary, bytes, cancellationToken);
            System.IO.File.Move(temporary, destination, true);
            foreach (var old in Directory.GetFiles(directory, "logo.*"))
            {
                if (!old.Equals(destination, StringComparison.OrdinalIgnoreCase))
                    System.IO.File.Delete(old);
            }
        }
        finally
        {
            if (System.IO.File.Exists(temporary)) System.IO.File.Delete(temporary);
        }

        TempData["BrandingNotice"] = "لوگوی شرکت با موفقیت بارگذاری شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        var path = FindLogo(CompanyId!.Value);
        if (path is not null) System.IO.File.Delete(path);
        TempData["BrandingNotice"] = "لوگوی شرکت حذف شد.";
        return RedirectToPage();
    }

    private string? FindLogo(int companyId)
    {
        var directory = DirectoryPath(companyId);
        if (!Directory.Exists(directory)) return null;
        return new[] { ".png", ".jpg", ".webp" }
            .Select(extension => Path.Combine(directory, "logo" + extension))
            .FirstOrDefault(System.IO.File.Exists);
    }

    private string? FindPromotionImage(int companyId)
    {
        var directory = DirectoryPath(companyId);
        if (!Directory.Exists(directory)) return null;
        return new[] { ".png", ".jpg", ".webp" }
            .Select(extension => Path.Combine(directory, "promotion" + extension))
            .FirstOrDefault(System.IO.File.Exists);
    }

    private string? FindNamedPromotionAsset(int companyId, string name)
    {
        var directory = DirectoryPath(companyId);
        if (!Directory.Exists(directory)) return null;
        return new[] { ".png", ".jpg", ".webp" }
            .Select(extension => Path.Combine(directory, name + extension))
            .FirstOrDefault(System.IO.File.Exists);
    }

    private static string? DetectExtension(byte[] bytes)
    {
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
            bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A) return ".png";
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) return ".jpg";
        if (bytes.Length >= 12 && System.Text.Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" &&
            System.Text.Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP") return ".webp";
        return null;
    }

    private static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" => "image/jpeg",
        ".webp" => "image/webp",
        _ => "application/octet-stream"
    };
}
