using System.Data;
using System.Globalization;
using ClosedXML.Excel;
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
    IConfiguration configuration,
    ISmsSender? sms = null) : PageModel
{
    public sealed record MemberRow(string UserId, string DisplayName, string Email, string RoleTitle, bool IsActive, string? VoipExtension);
    public IReadOnlyList<MemberRow> Members { get; private set; } = [];
    public bool CanAssignCompanyAdmin { get; private set; }
    public bool CanAssignDocumentController { get; private set; }
    public string? Message { get; private set; }
    public string? OneTimePasswordResetUrl { get; private set; }
    [BindProperty] public string NewUserDisplayName { get; set; } = "";
    [BindProperty] public string NewUserEmail { get; set; } = "";
    [BindProperty] public string NewUserPassword { get; set; } = "";
    [BindProperty] public string NewUserRole { get; set; } = "Employee";

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        Message = TempData["MembershipExcelNotice"] as string;
        await LoadMembersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string email, string role)
    {
        if (!await CanManageAsync()) return Forbid();

        var allowedRoles = CanAssignCompanyAdmin
            ? new[] { "Employee", "Technician", "WarehouseStaff", "WarehouseManager", "HRManager", "ProductionManager", "ProductionPlanner", "ProductionOperator", "QualityManager", "DocumentController", "FinanceManager", "CostAccountant", "CompanyAdmin" }
            : new[] { "Employee", "Technician", "WarehouseStaff", "WarehouseManager", "DocumentController" };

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

        var previousRole = existing?.Role;
        var wasActive = existing?.IsActive ?? false;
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

        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId,
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown",
            ActionKey = existing is null ? "company.member.membership_created" : "company.member.membership_updated",
            Description = existing is null
                ? "عضویت کاربر در شرکت ایجاد شد؛ نقش: " + role + "."
                : "عضویت کاربر در شرکت تغییر کرد؛ نقش قبلی: " + previousRole + "؛ نقش جدید: " + role
                    + "؛ وضعیت قبلی: " + (wasActive ? "فعال" : "غیرفعال") + "؛ وضعیت جدید: فعال.",
            EntityType = "PortalUser",
            EntityId = user.Id,
            OccurredAt = DateTime.UtcNow
        });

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
            AddMembershipDeactivationAudit(companyId, target.UserId, target.Role);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        else
        {
            target.IsActive = false;
            AddMembershipDeactivationAudit(companyId, target.UserId, target.Role);
            await db.SaveChangesAsync();
        }
        Message = "عضویت این کاربر در شرکت فعال غیرفعال شد.";
        await LoadMembersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostActivateAsync(string memberUserId)
    {
        if (!await CanManageAsync()) return Forbid();

        var companyId = companyScope.CompanyId!.Value;
        var target = await db.CompanyMemberships.IgnoreQueryFilters()
            .SingleOrDefaultAsync(m => m.UserId == memberUserId && m.CompanyId == companyId);

        if (target is null || target.IsActive)
        {
            ModelState.AddModelError(string.Empty, "عضویت موردنظر پیدا نشد یا قبلاً فعال شده است.");
            await LoadMembersAsync();
            return Page();
        }

        // Company admins may reactivate ordinary members only. Privileged memberships
        // remain under the control of the global system administrator.
        if (!CanAssignCompanyAdmin && target.Role is "CompanyAdmin" or "SuperAdmin")
            return Forbid();

        target.IsActive = true;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId,
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown",
            ActionKey = "company.member.activated",
            Description = "عضویت کاربر در شرکت دوباره فعال شد؛ نقش: " + target.Role + ".",
            EntityType = "PortalUser",
            EntityId = target.UserId,
            OccurredAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        Message = "عضویت کاربر در شرکت با موفقیت فعال شد.";
        await LoadMembersAsync();
        return Page();
    }

    private void AddMembershipDeactivationAudit(int companyId, string targetUserId, string role)
    {
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId,
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown",
            ActionKey = "company.member.deactivated",
            Description = "عضویت کاربر در شرکت غیرفعال شد؛ نقش هنگام غیرفعال‌سازی: " + role + ".",
            EntityType = "PortalUser",
            EntityId = targetUserId,
            OccurredAt = DateTime.UtcNow
        });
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
            ? new[] { "Employee", "Technician", "HRManager", "ProductionManager", "ProductionPlanner", "ProductionOperator", "QualityManager", "FinanceManager", "CostAccountant", "CompanyAdmin" }
            : new[] { "Employee", "Technician", "DocumentController" };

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

        if (targetUser.PhoneNumberConfirmed && !string.IsNullOrWhiteSpace(targetUser.PhoneNumber) && sms is not null)
        {
            try
            {
                await sms.SendAsync(targetUser.PhoneNumber,
                    $"صبا ظرف آسیا: مدیر سامانه درخواست بازنشانی گذرواژه شما را ثبت کرده است. برای انتخاب گذرواژه جدید از این پیوند امن استفاده کنید: {OneTimePasswordResetUrl}",
                    cancellationToken);
                Message = "پیوند یک‌بارمصرف با موفقیت به شماره موبایل تأییدشده کاربر پیامک شد.";
            }
            catch
            {
                Message = "پیوند یک‌بارمصرف ساخته شد، اما ارسال پیامک ناموفق بود. پیوند نمایش‌داده‌شده را از مسیر امن به کاربر تحویل دهید.";
            }
        }
        else
        {
            Message = "پیوند یک‌بارمصرف ساخته شد؛ شماره موبایل کاربر تأیید نشده یا سرویس پیامک فعال نیست. پیوند را از مسیر امن به کاربر تحویل دهید.";
        }
        await LoadMembersAsync();
        return Page();
    }

    private async Task<bool> CanManageAsync()
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return false;
        if (User.IsInRole("SuperAdmin"))
        {
            CanAssignCompanyAdmin = true;
            CanAssignDocumentController = true;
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
        CanAssignDocumentController = isCompanyAdmin;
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
                membership.Role == "SuperAdmin" ? "مدیرکل سامانه"
                    : membership.Role == "CompanyAdmin" ? "مدیر شرکت" : membership.Role == "HRManager" ? "مدیر منابع انسانی"
                    : membership.Role == "DocumentController" ? "کارشناس کنترل مستندات و کیفیت"
                    : membership.Role == "Technician" ? "کارشناس فناوری اطلاعات"
                    : membership.Role == "WarehouseManager" ? "مدیر انبار"
                    : membership.Role == "WarehouseStaff" ? "انباردار" : "کارمند",
                membership.IsActive,
                membership.VoipExtension))
            .ToListAsync();
    }


    [BindProperty] public IFormFile? MembershipExcelFile { get; set; }

    public IActionResult OnGetMembershipTemplate()
    {
        if (companyScope.CompanyId is null) return Forbid();
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("اعضا");
        var headers = new[] { "ایمیل حساب موجود", "نقش", "داخلی Issabel" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.Column(1).Width = 38; sheet.Column(2).Width = 22; sheet.Column(3).Width = 22;
        sheet.Column(1).Style.NumberFormat.Format = "@"; sheet.Column(3).Style.NumberFormat.Format = "@";
        sheet.SheetView.FreezeRows(1);
        var guide = workbook.Worksheets.Add("راهنما");
        guide.Cell(1, 1).Value = "الگوی ورود گروهی اعضای شرکت";
        guide.Cell(2, 1).Value = "این فایل فقط حساب‌های کاربری موجود در پورتال را به شرکت فعال اضافه یا عضویت آن‌ها را به‌روزرسانی می‌کند؛ حساب جدید یا گذرواژه ایجاد نمی‌کند.";
        guide.Cell(3, 1).Value = "ایمیل باید با حساب موجود مطابقت داشته باشد.";
        guide.Cell(4, 1).Value = "نقش‌های مجاز: Employee، Technician، WarehouseStaff، WarehouseManager؛ نقش HRManager و CompanyAdmin فقط برای SuperAdmin مجاز است.";
        guide.Cell(5, 1).Value = "داخلی اختیاری و فقط ۲ تا ۱۲ رقم انگلیسی؛ داخلی تکراری در یک شرکت پذیرفته نمی‌شود.";
        guide.Cell(6, 1).Value = "حداکثر ۵۰۰۰ ردیف؛ از وارد کردن گذرواژه یا اطلاعات محرمانه در این فایل خودداری کنید.";
        guide.Column(1).Width = 115; guide.Style.Alignment.WrapText = true;
        using var output = new MemoryStream(); workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "SabaWorkPortal-Memberships-Template.xlsx");
    }

    public async Task<IActionResult> OnPostImportExcelAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();
        if (MembershipExcelFile is null || MembershipExcelFile.Length == 0
            || !Path.GetExtension(MembershipExcelFile.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
            || MembershipExcelFile.Length > 10 * 1024 * 1024)
        { TempData["MembershipExcelNotice"] = "فایل .xlsx معتبر حداکثر ۱۰ مگابایت انتخاب کنید."; return RedirectToPage(); }

        var allowedRoles = CanAssignCompanyAdmin
            ? new[] { "Employee", "Technician", "HRManager", "CompanyAdmin" }
            : new[] { "Employee", "Technician", "DocumentController" };
        var created = 0; var updated = 0; var invalid = 0; var missing = 0; var duplicates = 0;
        try
        {
            await using var stream = new MemoryStream();
            await MembershipExcelFile.CopyToAsync(stream, cancellationToken);
            stream.Position = 0;
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.FirstOrDefault();
            if (sheet is null || sheet.Cell(1, 1).GetString().Trim() != "ایمیل حساب موجود")
            { TempData["MembershipExcelNotice"] = "ساختار فایل با الگوی نمونه اعضا مطابقت ندارد."; return RedirectToPage(); }
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            if (lastRow < 2 || lastRow > 5001)
            { TempData["MembershipExcelNotice"] = "فایل باید بین ۱ تا ۵۰۰۰ ردیف اطلاعات داشته باشد."; return RedirectToPage(); }

            var parsed = new List<(string Email, string Role, string Extension)>();
            var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenExtensions = new HashSet<string>(StringComparer.Ordinal);
            for (var row = 2; row <= lastRow; row++)
            {
                var email = sheet.Cell(row, 1).GetString().Trim();
                var role = sheet.Cell(row, 2).GetString().Trim();
                var extension = sheet.Cell(row, 3).GetString().Trim();
                if (email.Length == 0 && role.Length == 0 && extension.Length == 0) continue;
                if (email.Length is < 5 or > 254 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email)
                    || !allowedRoles.Contains(role, StringComparer.Ordinal)
                    || (extension.Length > 0 && (extension.Length is < 2 or > 12 || extension.Any(ch => !char.IsAsciiDigit(ch)))))
                { invalid++; continue; }
                if (!seenEmails.Add(email) || (extension.Length > 0 && !seenExtensions.Add(extension)))
                { duplicates++; continue; }
                parsed.Add((email, role, extension));
            }

            var companyId = companyScope.CompanyId!.Value;
            var normalizedEmails = parsed.Select(x => userManager.NormalizeEmail(x.Email) ?? x.Email.ToUpperInvariant()).Distinct().ToArray();
            var users = new Dictionary<string, PortalUser>(StringComparer.OrdinalIgnoreCase);
            foreach (var chunk in normalizedEmails.Chunk(500))
            {
                var found = await db.Users.Where(x => x.NormalizedEmail != null && chunk.Contains(x.NormalizedEmail))
                    .ToListAsync(cancellationToken);
                foreach (var user in found)
                    if (user.NormalizedEmail is not null) users[user.NormalizedEmail] = user;
            }

            var userIds = users.Values.Select(x => x.Id).Distinct().ToArray();
            var memberships = new Dictionary<string, UserCompanyMembership>(StringComparer.Ordinal);
            foreach (var chunk in userIds.Chunk(500))
            {
                var found = await db.CompanyMemberships.IgnoreQueryFilters()
                    .Where(x => x.CompanyId == companyId && chunk.Contains(x.UserId))
                    .ToListAsync(cancellationToken);
                foreach (var membership in found) memberships[membership.UserId] = membership;
            }

            // The database unique index reserves an extension for every membership,
            // including inactive memberships. Match that rule here to avoid a late
            // unique-key exception during the import transaction.
            var occupiedExtensions = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.VoipExtension != null)
                .Select(x => new { x.UserId, x.VoipExtension }).ToListAsync(cancellationToken);
            var eligibleRows = new List<(string Email, string Role, string Extension, PortalUser User, UserCompanyMembership? Existing)>();
            foreach (var row in parsed)
            {
                var normalized = userManager.NormalizeEmail(row.Email) ?? row.Email.ToUpperInvariant();
                if (!users.TryGetValue(normalized, out var user))
                {
                    missing++;
                    continue;
                }

                memberships.TryGetValue(user.Id, out var existing);
                if (existing?.Role == "SuperAdmin" || (!CanAssignCompanyAdmin && existing?.Role == "CompanyAdmin"))
                {
                    invalid++;
                    continue;
                }

                eligibleRows.Add((row.Email, row.Role, row.Extension, user, existing));
            }

            // Resolve all requested mappings as a final-state plan. If one row is
            // rejected because its target extension is held by a non-imported member,
            // its old extension becomes reserved again and may invalidate another row.
            // Iterate until no further row must be rejected; this avoids row-order bugs.
            var acceptedRows = eligibleRows.ToList();
            while (true)
            {
                var candidateUserIds = acceptedRows.Select(x => x.User.Id).ToHashSet(StringComparer.Ordinal);
                var fixedExtensionOwners = occupiedExtensions
                    .Where(x => !candidateUserIds.Contains(x.UserId) && !string.IsNullOrWhiteSpace(x.VoipExtension))
                    .GroupBy(x => x.VoipExtension!, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.UserId).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);

                var rejected = acceptedRows
                    .Where(row => row.Extension.Length > 0
                        && fixedExtensionOwners.TryGetValue(row.Extension, out var owners)
                        && owners.Any(owner => owner != row.User.Id))
                    .ToList();

                if (rejected.Count == 0)
                    break;

                foreach (var row in rejected)
                {
                    acceptedRows.Remove(row);
                    duplicates++;
                }
            }

            var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            foreach (var row in acceptedRows)
            {
                var existing = row.Existing;
                if (existing is null)
                {
                    existing = new UserCompanyMembership { UserId = row.User.Id, CompanyId = companyId };
                    db.CompanyMemberships.Add(existing);
                    created++;
                }
                else updated++;

                existing.Role = row.Role;
                existing.IsActive = true;
                existing.VoipExtension = row.Extension.Length == 0 ? null : row.Extension;
            }

            if (created + updated > 0)
            {
                db.ActivityLogs.Add(new PortalActivityLog
                {
                    CompanyId = companyId, UserId = actorId, ActionKey = "company.memberships.excel_imported",
                    Description = $"ورود Excel اعضا: {created} عضویت جدید؛ {updated} به‌روزرسانی؛ {missing} حساب پیدا نشد؛ {invalid} نامعتبر؛ {duplicates} تکراری.",
                    EntityType = "CompanyMembershipImport", EntityId = (created + updated).ToString(CultureInfo.InvariantCulture), OccurredAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException)
        { TempData["MembershipExcelNotice"] = "فایل Excel قابل خواندن نیست؛ از الگوی نمونه استفاده کنید."; return RedirectToPage(); }

        TempData["MembershipExcelNotice"] = $"ورود اعضا پایان یافت؛ عضویت جدید: {created}، به‌روزرسانی: {updated}، حساب پیدا نشد: {missing}، نامعتبر: {invalid}، تکراری: {duplicates}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = companyScope.CompanyId!.Value;
        var rows = await (from membership in db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                          join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
                          where membership.CompanyId == companyId
                          orderby user.DisplayName, user.Email
                          select new { user.DisplayName, user.Email, membership.Role, membership.IsActive, membership.VoipExtension })
            .Take(50000).ToListAsync(cancellationToken);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("اعضای شرکت");
        var headers = new[] { "نام", "ایمیل", "نقش", "وضعیت", "داخلی Issabel" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        for (var i = 0; i < rows.Count; i++)
        {
            var r = i + 2; var x = rows[i];
            sheet.Cell(r, 1).Value = x.DisplayName; sheet.Cell(r, 2).Value = x.Email ?? "";
            sheet.Cell(r, 3).Value = x.Role; sheet.Cell(r, 4).Value = x.IsActive ? "فعال" : "غیرفعال";
            sheet.Cell(r, 5).Value = x.VoipExtension ?? "";
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.SheetView.FreezeRows(1); sheet.Columns().AdjustToContents(1, 60);
        using var output = new MemoryStream(); workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SabaWorkPortal-Memberships-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }

}