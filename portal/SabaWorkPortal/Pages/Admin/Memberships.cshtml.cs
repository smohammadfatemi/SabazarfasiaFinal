using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Admin;

[Authorize]
public sealed class MembershipsModel(
    PortalDbContext db,
    UserManager<PortalUser> userManager,
    ICompanyScope companyScope,
    IConfiguration configuration) : PageModel
{
    public sealed record MemberRow(string UserId, string DisplayName, string Email, string RoleTitle, bool IsActive, string? VoipExtension);
    public IReadOnlyList<MemberRow> Members { get; private set; } = [];
    public bool CanAssignCompanyAdmin { get; private set; }
    public string? Message { get; private set; }
    public string? OneTimePasswordResetUrl { get; private set; }
    [BindProperty] public string NewUserDisplayName { get; set; } = "";
    [BindProperty] public string NewUserEmail { get; set; } = "";
    [BindProperty] public string NewUserPassword { get; set; } = "";
    [BindProperty] public string NewUserRole { get; set; } = "Employee";

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        await LoadMembersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string email, string role)
    {
        if (!await CanManageAsync()) return Forbid();

        var allowedRoles = CanAssignCompanyAdmin
            ? new[] { "Employee", "Technician", "CompanyAdmin" }
            : new[] { "Employee", "Technician" };

        if (string.IsNullOrWhiteSpace(email) || !allowedRoles.Contains(role, StringComparer.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "اطلاعات ورودی یا نقش انتخاب‌شده معتبر نیست.");
            await LoadMembersAsync();
            return Page();
        }

        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            ModelState.AddModelError(nameof(email), "حساب کاربری با این ایمیل پیدا نشد. ابتدا حساب کاربری را ایجاد کنید.");
            await LoadMembersAsync();
            return Page();
        }

        var companyId = companyScope.CompanyId!.Value;
        var existing = await db.CompanyMemberships.IgnoreQueryFilters()
            .SingleOrDefaultAsync(m => m.UserId == user.Id && m.CompanyId == companyId);

        if (existing is not null
            && !CanAssignCompanyAdmin
            && existing.Role is "CompanyAdmin" or "SuperAdmin")
        {
            ModelState.AddModelError(string.Empty,
                "مدیر شرکت مجاز به تغییر نقش یا فعال‌سازی مجدد عضویت مدیران و مدیرکل سامانه نیست.");
            await LoadMembersAsync();
            return Page();
        }

        if (existing is null)
        {
            db.CompanyMemberships.Add(new UserCompanyMembership
            {
                UserId = user.Id,
                CompanyId = companyId,
                Role = role,
                IsActive = true
            });
        }
        else
        {
            existing.Role = role;
            existing.IsActive = true;
        }

        await db.SaveChangesAsync();
        Message = "عضویت با موفقیت ثبت یا به‌روزرسانی شد.";
        await LoadMembersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeactivateAsync(string memberUserId)
    {
        if (!await CanManageAsync()) return Forbid();

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(memberUserId) || memberUserId == currentUserId)
        {
            ModelState.AddModelError(string.Empty, "غیرفعال‌سازی حساب خودتان مجاز نیست.");
            await LoadMembersAsync();
            return Page();
        }

        var companyId = companyScope.CompanyId!.Value;
        var target = await db.CompanyMemberships.IgnoreQueryFilters()
            .SingleOrDefaultAsync(m => m.UserId == memberUserId && m.CompanyId == companyId);

        if (target is null || !target.IsActive)
        {
            ModelState.AddModelError(string.Empty, "عضویت موردنظر پیدا نشد یا قبلاً غیرفعال شده است.");
            await LoadMembersAsync();
            return Page();
        }

        // Company admins may not deactivate memberships with equal or higher privilege.
        // SuperAdmin memberships are reserved to the global system administrator.
        if (target.Role == "SuperAdmin")
        {
            ModelState.AddModelError(string.Empty, "عضویت مدیرکل سامانه از این صفحه قابل غیرفعال‌سازی نیست.");
            await LoadMembersAsync();
            return Page();
        }

        if (!CanAssignCompanyAdmin && target.Role == "CompanyAdmin")
        {
            return Forbid();
        }

        if (target.Role == "CompanyAdmin")
        {
            // Serialize administrator-count checks so two concurrent requests cannot
            // both deactivate the final active administrators at the same time.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var activeCompanyAdmins = await db.CompanyMemberships.IgnoreQueryFilters()
                .CountAsync(m => m.CompanyId == companyId && m.IsActive && m.Role == "CompanyAdmin");

            if (activeCompanyAdmins <= 1)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(string.Empty,
                    "غیرفعال‌سازی آخرین مدیر فعال شرکت مجاز نیست. ابتدا مدیر دیگری برای شرکت تعیین کنید.");
                await LoadMembersAsync();
                return Page();
            }

            target.IsActive = false;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        else
        {
            target.IsActive = false;
            await db.SaveChangesAsync();
        }
        Message = "عضویت این کاربر در شرکت فعال غیرفعال شد.";
        await LoadMembersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostSetVoipExtensionAsync(string memberUserId, string? voipExtension)
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = companyScope.CompanyId!.Value;
        var normalized = string.IsNullOrWhiteSpace(voipExtension) ? null : voipExtension.Trim();
        if (normalized is not null && (normalized.Length is < 2 or > 12 || normalized.Any(ch => !char.IsAsciiDigit(ch))))
        {
            ModelState.AddModelError(string.Empty, "شماره داخلی باید فقط شامل ۲ تا ۱۲ رقم انگلیسی باشد.");
            await LoadMembersAsync();
            return Page();
        }
        var target = await db.CompanyMemberships.IgnoreQueryFilters().SingleOrDefaultAsync(m => m.UserId == memberUserId && m.CompanyId == companyId && m.IsActive);
        if (target is null)
        {
            ModelState.AddModelError(string.Empty, "عضویت فعال کاربر در شرکت جاری پیدا نشد.");
            await LoadMembersAsync();
            return Page();
        }
        if (normalized is not null)
        {
            var duplicate = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking().AnyAsync(m => m.CompanyId == companyId && m.UserId != memberUserId && m.VoipExtension == normalized);
            if (duplicate)
            {
                ModelState.AddModelError(string.Empty, "این داخلی قبلاً به عضو دیگری در همین شرکت اختصاص یافته است.");
                await LoadMembersAsync();
                return Page();
            }
        }
        var previous = target.VoipExtension;
        target.VoipExtension = normalized;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId,
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown",
            ActionKey = "voip.extension_mapping.updated",
            Description = "نگاشت داخلی تلفن عضو شرکت تغییر کرد؛ داخلی قبلی: " + (previous ?? "بدون نگاشت") + "؛ داخلی جدید: " + (normalized ?? "بدون نگاشت") + ".",
            EntityType = "CompanyMembership",
            EntityId = target.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        Message = "نگاشت داخلی تلفن با موفقیت ذخیره شد.";
        await LoadMembersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAccountAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();

        NewUserDisplayName = (NewUserDisplayName ?? "").Trim();
        NewUserEmail = (NewUserEmail ?? "").Trim();
        NewUserPassword = NewUserPassword ?? "";

        var allowedRoles = CanAssignCompanyAdmin
            ? new[] { "Employee", "Technician", "CompanyAdmin" }
            : new[] { "Employee", "Technician" };

        if (NewUserDisplayName.Length is < 2 or > 80)
            ModelState.AddModelError(nameof(NewUserDisplayName), "نام کاربر باید بین ۲ تا ۸۰ نویسه باشد.");
        if (NewUserEmail.Length is < 5 or > 254 ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(NewUserEmail))
            ModelState.AddModelError(nameof(NewUserEmail), "ایمیل واردشده معتبر نیست.");
        if (NewUserPassword.Length is < 10 or > 128)
            ModelState.AddModelError(nameof(NewUserPassword), "گذرواژه اولیه باید بین ۱۰ تا ۱۲۸ نویسه باشد.");
        if (!allowedRoles.Contains(NewUserRole, StringComparer.Ordinal))
            ModelState.AddModelError(nameof(NewUserRole), "واگذاری نقش انتخاب‌شده مجاز نیست.");

        if (!ModelState.IsValid)
        {
            await LoadMembersAsync();
            return Page();
        }

        var companyId = companyScope.CompanyId!.Value;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        if (await userManager.FindByEmailAsync(NewUserEmail) is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            ModelState.AddModelError(nameof(NewUserEmail), "برای این ایمیل حساب کاربری وجود دارد؛ از فرم افزودن عضو موجود استفاده کنید.");
            await LoadMembersAsync();
            return Page();
        }

        var newUser = new PortalUser
        {
            UserName = NewUserEmail,
            Email = NewUserEmail,
            DisplayName = NewUserDisplayName,
            EmailConfirmed = false
        };

        var createResult = await userManager.CreateAsync(newUser, NewUserPassword);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            foreach (var error in createResult.Errors)
                ModelState.AddModelError(string.Empty, "ایجاد حساب ناموفق بود: " + error.Description);
            await LoadMembersAsync();
            return Page();
        }

        db.CompanyMemberships.Add(new UserCompanyMembership
        {
            UserId = newUser.Id,
            CompanyId = companyId,
            Role = NewUserRole,
            IsActive = true
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId,
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown",
            ActionKey = "company.member.account_created",
            Description = "حساب کاربری جدید ایجاد و به شرکت اضافه شد: " + NewUserEmail,
            EntityType = "PortalUser",
            EntityId = newUser.Id,
            OccurredAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        NewUserPassword = "";
        Message = "حساب کاربری و عضویت شرکت با موفقیت ایجاد شد. گذرواژه اولیه را از مسیر امن به کاربر تحویل دهید.";
        await LoadMembersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostGeneratePasswordResetLinkAsync(string memberUserId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();
        Response.Headers["Cache-Control"] = "no-store";

        var companyId = companyScope.CompanyId!.Value;
        var membership = await db.CompanyMemberships.IgnoreQueryFilters()
            .AsNoTracking()
            .SingleOrDefaultAsync(m => m.UserId == memberUserId && m.CompanyId == companyId && m.IsActive, cancellationToken);

        if (membership is null)
        {
            ModelState.AddModelError(string.Empty, "عضویت فعال این کاربر در شرکت جاری پیدا نشد.");
            await LoadMembersAsync();
            return Page();
        }
        if (!CanAssignCompanyAdmin && membership.Role is "CompanyAdmin" or "SuperAdmin")
            return Forbid();

        var publicBaseUrl = configuration["PublicBaseUrl"];
        if (!Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out var publicBaseUri)
            || publicBaseUri.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(publicBaseUri.UserInfo)
            || !string.IsNullOrEmpty(publicBaseUri.Query)
            || !string.IsNullOrEmpty(publicBaseUri.Fragment))
        {
            ModelState.AddModelError(string.Empty, "برای ساخت پیوند بازیابی، ابتدا نشانی HTTPS معتبر را در PublicBaseUrl تنظیم کنید.");
            await LoadMembersAsync();
            return Page();
        }

        var targetUser = await userManager.FindByIdAsync(memberUserId);
        if (targetUser is null)
        {
            ModelState.AddModelError(string.Empty, "حساب کاربری عضو پیدا نشد.");
            await LoadMembersAsync();
            return Page();
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(targetUser);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var resetPath = $"/Account/ResetPassword?user={Uri.EscapeDataString(targetUser.Id)}&token={Uri.EscapeDataString(encodedToken)}";
        OneTimePasswordResetUrl = new Uri(publicBaseUri, resetPath).AbsoluteUri;

        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId,
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown",
            ActionKey = "account.password_reset_link.issued",
            Description = "پیوند یک‌بارمصرف بازیابی گذرواژه برای عضو شرکت ایجاد شد.",
            EntityType = "PortalUser",
            EntityId = targetUser.Id,
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        Message = "پیوند یک‌بارمصرف ساخته شد؛ آن را فقط از مسیر امن و خارج از این سامانه به کاربر تحویل دهید.";
        await LoadMembersAsync();
        return Page();
    }

    private async Task<bool> CanManageAsync()
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return false;
        if (User.IsInRole("SuperAdmin"))
        {
            CanAssignCompanyAdmin = true;
            return true;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return false;

        var isCompanyAdmin = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(m => m.UserId == userId
                && m.CompanyId == companyId
                && m.IsActive
                && m.Role == "CompanyAdmin");

        CanAssignCompanyAdmin = false;
        return isCompanyAdmin;
    }

    private async Task LoadMembersAsync()
    {
        var companyId = companyScope.CompanyId;
        if (companyId is null) return;

        Members = await (
            from membership in db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
            where membership.CompanyId == companyId.Value
            orderby user.DisplayName, user.Email
            select new MemberRow(
                user.Id,
                user.DisplayName,
                user.Email ?? "",
                membership.Role == "CompanyAdmin" ? "مدیر شرکت"
                    : membership.Role == "Technician" ? "کارشناس فناوری اطلاعات" : "کارمند",
                membership.IsActive,
                membership.VoipExtension))
            .ToListAsync();
    }
}
