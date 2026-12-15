using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Reports;

[Authorize]
public sealed class EmployerRequirementsModel(PortalDbContext db) : PageModel
{
    private static readonly SemaphoreSlim FileGate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private static readonly PersianCalendar PersianCalendar = new();
    private const int MaxRecords = 5000;

    public sealed record RequirementHistory(string Action, string Details, DateTime AtUtc, string Actor);
    public sealed record RequirementEntry(
        string Id, int CompanyId, string Title, string FullText, string Module, string Priority,
        string AcceptanceCriteria, string Status, DateTime CreatedAtUtc, string CreatedBy,
        IReadOnlyList<RequirementHistory> History)
    {
        public string DueDatePersian { get; init; } = "";
    }

    public sealed record MenuReviewEntry(
        string Key, string Group, string Title, string Url, bool DataEntry, bool Workflow,
        bool AccessControl, bool Reports, bool SecurityAudit, bool Approved,
        DateTime? ApprovedAtUtc, string ApprovedBy, int ReviewVersion);

    private sealed record MenuSeed(string Key, string Group, string Title, string Url);
    private static readonly IReadOnlyList<MenuSeed> MenuCatalog =
    [
        new("workspace","میزکار و پایش","میزکار","/"),
        new("report-builder","میزکار و پایش","ساخت گزارش","/Reports/Builder"),
        new("release-history","میزکار و پایش","تغییرات و نسخه‌های سامانه","/Reports/Updates"),
        new("activity","میزکار و پایش","رویدادهای سازمان","/Activity"),
        new("crm-overview","فروش و مشتریان","نمای کلی مشتریان","/CRM"),
        new("crm-customers","فروش و مشتریان","دفتر مشتریان","/CRM/Customers"),
        new("crm-opportunities","فروش و مشتریان","فرصت‌های فروش","/CRM/Opportunities"),
        new("crm-target-groups","فروش و مشتریان","گروه‌های هدف","/CRM/TargetGroups"),
        new("crm-campaigns","فروش و مشتریان","کمپین‌های بازاریابی","/CRM/Campaigns"),
        new("crm-followups","فروش و مشتریان","پیگیری‌های فروش","/CRM/FollowUps"),
        new("crm-price-requests","فروش و مشتریان","درخواست‌های قیمت","/CRM/PriceRequests"),
        new("crm-quotations","فروش و مشتریان","پیش‌فاکتورها","/CRM/Quotations"),
        new("crm-quotation-templates","فروش و مشتریان","قالب پیش‌فاکتور","/CRM/QuotationTemplate"),
        new("crm-sales-report","فروش و مشتریان","گزارش فروش","/CRM/SalesReport"),
        new("crm-calls","فروش و مشتریان","مرکز تماس","/CRM/Calls"),
        new("it-my-requests","خدمات فناوری اطلاعات","درخواست‌های من","/Requests"),
        new("it-new-request","خدمات فناوری اطلاعات","ثبت درخواست جدید","/Requests/New"),
        new("it-technician","خدمات فناوری اطلاعات","میز کارشناسان","/Technician"),
        new("it-technician-reports","خدمات فناوری اطلاعات","گزارش کارشناسان","/Technician/Reports"),
        new("it-security-events","خدمات فناوری اطلاعات","رخدادهای امنیتی و رمز عبور","/Activity?Category=security"),
        new("it-audit-archive","خدمات فناوری اطلاعات","آرشیو جداگانه لاگ‌ها","/Activity/Archive"),
        new("projects","پروژه‌ها و وظایف","پروژه‌ها","/Projects"),
        new("project-tasks","پروژه‌ها و وظایف","میز وظایف","/Projects/TaskDesk"),
        new("project-reports","پروژه‌ها و وظایف","گزارش پروژه‌ها","/Projects/Report"),
        new("project-roadmap","پروژه‌ها و وظایف","نقشه راه توسعه","/Projects/Roadmap"),
        new("project-request-archive","پروژه‌ها و وظایف","آرشیو درخواست‌ها و پیشرفت","/Projects/RequestArchive"),
        new("personnel","منابع انسانی و پرسنلی","فهرست و پرونده کارکنان","/Personnel"),
        new("payroll","منابع انسانی و پرسنلی","فیش حقوقی و آرشیو پرداخت","/Personnel/Payroll"),
        new("employment-orders","منابع انسانی و پرسنلی","احکام و سوابق استخدامی","/Personnel/Orders"),
        new("leave","منابع انسانی و پرسنلی","مرخصی و کاردکس","/Personnel/Leave"),
        new("suggestions-home","بهبود مستمر و نظام پیشنهادها","میزکار و پایش","/Suggestions"),
        new("suggestions-submit","بهبود مستمر و نظام پیشنهادها","ثبت پیشنهاد جدید","/Suggestions/Submit"),
        new("suggestions-mine","بهبود مستمر و نظام پیشنهادها","پیشنهادهای من","/Suggestions/My"),
        new("suggestions-committee","بهبود مستمر و نظام پیشنهادها","کارتابل ارزیابی کمیته","/Suggestions/Committee"),
        new("suggestions-pilots","بهبود مستمر و نظام پیشنهادها","برنامه‌ریزی و اجرای پایلوت","/Suggestions/Pilots"),
        new("suggestions-implementation","بهبود مستمر و نظام پیشنهادها","استقرار و اثربخشی","/Suggestions/Implementation"),
        new("suggestions-finance","بهبود مستمر و نظام پیشنهادها","تأیید مالی و پاداش","/Suggestions/Finance"),
        new("suggestions-reports","بهبود مستمر و نظام پیشنهادها","گزارش‌ها و شاخص‌ها","/Suggestions/Reports"),
        new("suggestions-settings","بهبود مستمر و نظام پیشنهادها","سیاست و تنظیمات","/Suggestions/Settings"),
        new("manufacturing-home","تولید و عملیات","داشبورد تولید","/Manufacturing"),
        new("manufacturing-engineering","تولید و عملیات","مهندسی محصول و BOM","/Manufacturing/Engineering"),
        new("manufacturing-orders","تولید و عملیات","برنامه و دستور تولید","/Manufacturing/Orders"),
        new("manufacturing-execution","تولید و عملیات","اجرای عملیات تولید","/Manufacturing/Execution"),
        new("manufacturing-traceability","تولید و عملیات","ردیابی مواد و محصول","/Manufacturing/Traceability"),
        new("manufacturing-improvement","تولید و عملیات","اقدام اصلاحی و اثربخشی","/Manufacturing/Improvement"),
        new("finance-home","حسابداری و امور مالی","داشبورد مالی","/Finance"),
        new("finance-journals","حسابداری و امور مالی","اسناد حسابداری","/Finance/Journals"),
        new("finance-ledger","حسابداری و امور مالی","دفتر کل","/Finance/Ledger"),
        new("finance-trial-balance","حسابداری و امور مالی","تراز آزمایشی","/Finance/TrialBalance"),
        new("finance-ratios","حسابداری و امور مالی","تحلیل نسبت‌های مالی","/Finance/Ratios"),
        new("finance-statements","حسابداری و امور مالی","صورت‌های مالی","/Finance/Statements"),
        new("finance-budgets","حسابداری و امور مالی","بودجه و انحراف عملکرد","/Finance/Budgets"),
        new("finance-payables","حسابداری و امور مالی","پرداخت‌ها و بدهی‌ها","/Finance/Payables"),
        new("finance-costing","حسابداری و امور مالی","بهای تمام‌شده و حسابداری صنعتی","/Finance/Costing"),
        new("finance-setup","حسابداری و امور مالی","سرفصل‌ها و اطلاعات پایه","/Finance/Setup"),
        new("finance-tadbir","حسابداری و امور مالی","یکپارچه‌سازی مالی تدبیر","/Finance/Tadbir"),
        new("finance-imported-docs","حسابداری و امور مالی","اسناد تاریخی تدبیر","/Finance/ImportedDocuments"),
        new("procurement-suppliers","انبار و دارایی‌ها","تدارکات و خرید","/Procurement/Suppliers"),
        new("procurement-requests","انبار و دارایی‌ها","درخواست‌های خرید","/Procurement/Requests"),
        new("procurement-quotations","انبار و دارایی‌ها","استعلام بها و مقایسه پیشنهادها","/Procurement/Quotations"),
        new("procurement-orders","انبار و دارایی‌ها","سفارش‌های خرید","/Procurement/Orders"),
        new("procurement-invoices","انبار و دارایی‌ها","فاکتور تأمین‌کنندگان و تطبیق مالی","/Procurement/Invoices"),
        new("procurement-receipts","انبار و دارایی‌ها","رسید کالا و ورود به انبار","/Procurement/Receipts"),
        new("warehouse","انبار و دارایی‌ها","انبار و موجودی","/Warehouse"),
        new("equipment","انبار و دارایی‌ها","دفتر تجهیزات و اموال","/Equipment"),
        new("maintenance-assets","انبار و دارایی‌ها","بانک دارایی‌ها","/Maintenance/Assets"),
        new("maintenance-plans","انبار و دارایی‌ها","برنامه نگهداری PM","/Maintenance/Plans"),
        new("maintenance-workorders","انبار و دارایی‌ها","درخواست خرابی و دستورکار","/Maintenance/WorkOrders"),
        new("maintenance-spares","انبار و دارایی‌ها","قطعات یدکی و مصرف انبار","/Maintenance/SpareParts"),
        new("maintenance-downtime","انبار و دارایی‌ها","نفرساعت و توقف تجهیزات","/Maintenance/LaborDowntime"),
        new("maintenance-rca","انبار و دارایی‌ها","تحلیل علت ریشه‌ای","/Maintenance/Rca"),
        new("maintenance-capa","انبار و دارایی‌ها","اقدامات اصلاحی و پیشگیرانه","/Maintenance/Capa"),
        new("maintenance-return","انبار و دارایی‌ها","تأیید بازگشت به سرویس","/Maintenance/ReturnToService"),
        new("messages","پیام‌رسان‌ها و ارتباطات","پیام‌رسان داخلی","/Messages"),
        new("notifications","پیام‌رسان‌ها و ارتباطات","اعلان‌های سازمانی","/Notifications"),
        new("notes","پیام‌رسان‌ها و ارتباطات","یادداشت و یادآوری","/Notes"),
        new("activity-history","پیام‌رسان‌ها و ارتباطات","تاریخچه فعالیت","/Activity"),
        new("correspondence","پیام‌رسان‌ها و ارتباطات","دبیرخانه و مکاتبات","/Correspondence"),
        new("admin-integrations","مدیریت سازمان","مرکز اتصال و یکپارچه‌سازی","/Admin/Integrations"),
        new("admin-memberships","مدیریت سازمان","کاربران و عضویت‌ها","/Admin/Memberships"),
        new("admin-passwords","مدیریت سازمان","مدیریت گذرواژه کاربران","/Admin/PasswordManagement"),
        new("admin-groups","مدیریت سازمان","گروه‌ها و تیم‌های سازمانی","/Admin/UserGroups"),
        new("admin-permissions","مدیریت سازمان","نقش‌ها و دسترسی منوها","/Admin/RolePermissions"),
        new("admin-branding","مدیریت سازمان","تنظیمات ظاهر و لوگو","/Admin/Branding"),
        new("profile","حساب کاربری","پروفایل من","/Profile"),
        new("change-password","حساب کاربری","تغییر گذرواژه","/Account/ChangePassword"),
        new("company-select","حساب کاربری","انتخاب شرکت فعال","/Companies/Select")
    ];

    public IReadOnlyList<RequirementEntry> Requirements { get; private set; } = [];
    public IReadOnlyList<MenuReviewEntry> MenuReviews { get; private set; } = [];
    public bool CanManageStatus { get; private set; }
    public int TotalCount => Requirements.Count;
    public int CompletedCount => Requirements.Count(x => x.Status == "تکمیل‌شده");
    public int RemainingCount => Math.Max(0, TotalCount - CompletedCount);
    public int OverdueCount => Requirements.Count(IsOverdue);
    public int CompletedPercent => Percent(CompletedCount, TotalCount);
    public int RemainingPercent => Percent(RemainingCount, TotalCount);
    public int OverduePercent => Percent(OverdueCount, TotalCount);
    public int ApprovedMenuCount => MenuReviews.Count(x => x.Approved);
    public int MenuPendingCount => Math.Max(0, MenuReviews.Count - ApprovedMenuCount);
    public int MenuApprovalPercent => Percent(ApprovedMenuCount, MenuReviews.Count);

    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string FullText { get; set; } = "";
    [BindProperty] public string Module { get; set; } = "عمومی";
    [BindProperty] public string Priority { get; set; } = "بالا";
    [BindProperty] public string AcceptanceCriteria { get; set; } = "";
    [BindProperty] public string DueDatePersian { get; set; } = "";
    [BindProperty] public string RequirementId { get; set; } = "";
    [BindProperty] public string NewStatus { get; set; } = "";
    [BindProperty] public string ReviewKey { get; set; } = "";
    [BindProperty] public bool DataEntry { get; set; }
    [BindProperty] public bool Workflow { get; set; }
    [BindProperty] public bool AccessControl { get; set; }
    [BindProperty] public bool Reports { get; set; }
    [BindProperty] public bool SecurityAudit { get; set; }
    [BindProperty] public bool ConfirmApproval { get; set; }

    private static int Percent(int value, int total) => total == 0 ? 0 : (int)Math.Round(value * 100d / total, MidpointRounding.AwayFromZero);

    private static string NormalizeDigits(string value)
    {
        var chars = value.Trim().Select(c => c switch
        {
            >= '۰' and <= '۹' => (char)('0' + c - '۰'),
            >= '٠' and <= '٩' => (char)('0' + c - '٠'),
            _ => c
        }).ToArray();
        return new string(chars);
    }

    private static bool TryParsePersianDate(string? value, out DateTime date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var parts = NormalizeDigits(value).Split(new[] { '/', '-' }, StringSplitOptions.TrimEntries);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var year) || !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var day)) return false;
        try { date = PersianCalendar.ToDateTime(year, month, day, 23, 59, 59, 0); return true; }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    public bool IsOverdue(RequirementEntry item)
    {
        if (item.Status == "تکمیل‌شده" || item.Status == "ردشده" || !TryParsePersianDate(item.DueDatePersian, out var due)) return false;
        return due.Date < PersianFiscalCalendar.TehranNow(DateTime.UtcNow).Date;
    }

    private string StorePath(int companyId, string suffix)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SabaWorkPortal", "EmployerRequirements");
        Directory.CreateDirectory(root);
        return suffix == "requests"
            ? Path.Combine(root, $"company-{companyId}.json")
            : Path.Combine(root, $"company-{companyId}-{suffix}.json");
    }

    private async Task<List<RequirementEntry>> ReadRequirementsAsync(int companyId, CancellationToken ct)
    {
        var path = StorePath(companyId, "requests");
        if (!System.IO.File.Exists(path)) return [];
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return await JsonSerializer.DeserializeAsync<List<RequirementEntry>>(stream, JsonOptions, ct) ?? [];
    }

    private async Task<List<MenuReviewEntry>> ReadReviewsAsync(int companyId, CancellationToken ct)
    {
        var path = StorePath(companyId, "menu-review");
        List<MenuReviewEntry> saved = [];
        if (System.IO.File.Exists(path))
        {
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
            saved = await JsonSerializer.DeserializeAsync<List<MenuReviewEntry>>(stream, JsonOptions, ct) ?? [];
        }
        var byKey = saved.Where(x => x.ReviewVersion == 1).ToDictionary(x => x.Key, StringComparer.Ordinal);
        return MenuCatalog.Select(seed => byKey.TryGetValue(seed.Key, out var item)
            ? item
            : new MenuReviewEntry(seed.Key, seed.Group, seed.Title, seed.Url, false, false, false, false, false, false, null, "", 1)).ToList();
    }

    private async Task WriteJsonAsync<T>(string path, T items, CancellationToken ct)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await JsonSerializer.SerializeAsync(stream, items, JsonOptions, ct);
            System.IO.File.Move(temp, path, true);
        }
        finally { if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp); }
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        await FileGate.WaitAsync(ct);
        try
        {
            Requirements = (await ReadRequirementsAsync(companyId, ct)).Where(x => x.CompanyId == companyId).OrderByDescending(x => x.CreatedAtUtc).ToList();
            MenuReviews = await ReadReviewsAsync(companyId, ct);
        }
        finally { FileGate.Release(); }
    }

    private async Task<bool> IsCompanyMemberAsync(int companyId, string userId, CancellationToken ct) =>
        User.IsInRole("SuperAdmin") || await db.CompanyMemberships.AsNoTracking().AnyAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct);

    private async Task<bool> IsCompanyAdminAsync(int companyId, string userId, CancellationToken ct) =>
        User.IsInRole("SuperAdmin") || await db.CompanyMemberships.AsNoTracking().AnyAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin", ct);

    private async Task<(IActionResult? Result, int CompanyId, string UserId)> AuthorizeCompanyAsync(CancellationToken ct, bool requireAdmin)
    {
        var companyId = db.CurrentCompanyId ?? 0;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        if (companyId <= 0 || string.IsNullOrWhiteSpace(userId) || !await IsCompanyMemberAsync(companyId, userId, ct))
            return (Forbid(), companyId, userId);
        if (requireAdmin && !await IsCompanyAdminAsync(companyId, userId, ct))
            return (Forbid(), companyId, userId);
        return (null, companyId, userId);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        var (auth, companyId, _) = await AuthorizeCompanyAsync(cancellationToken, false);
        if (auth is not null) return auth;
        CanManageStatus = await IsCompanyAdminAsync(companyId, User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken);
        await LoadAsync(companyId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        Title = (Title ?? "").Trim(); FullText = (FullText ?? "").Trim(); Module = (Module ?? "عمومی").Trim();
        Priority = (Priority ?? "بالا").Trim(); AcceptanceCriteria = (AcceptanceCriteria ?? "").Trim();
        DueDatePersian = NormalizeDigits(DueDatePersian ?? "");
        if (Title.Length is < 4 or > 180) ModelState.AddModelError(nameof(Title), "عنوان باید بین ۴ تا ۱۸۰ نویسه باشد.");
        if (FullText.Length is < 10 or > 10000) ModelState.AddModelError(nameof(FullText), "شرح کامل باید بین ۱۰ تا ۱۰٬۰۰۰ نویسه باشد.");
        if (Module.Length > 80) ModelState.AddModelError(nameof(Module), "نام بخش حداکثر ۸۰ نویسه است.");
        if (AcceptanceCriteria.Length > 2000) ModelState.AddModelError(nameof(AcceptanceCriteria), "معیار پذیرش حداکثر ۲٬۰۰۰ نویسه است.");
        if (Priority is not ("فوری" or "بالا" or "متوسط" or "عادی")) ModelState.AddModelError(nameof(Priority), "اولویت معتبر نیست.");
        if (!string.IsNullOrWhiteSpace(DueDatePersian) && !TryParsePersianDate(DueDatePersian, out _)) ModelState.AddModelError(nameof(DueDatePersian), "مهلت را به صورت سال/ماه/روز شمسی وارد کنید.");
        var (auth, companyId, userId) = await AuthorizeCompanyAsync(cancellationToken, false);
        if (auth is not null) return auth;
        if (!ModelState.IsValid) { await LoadAsync(companyId, cancellationToken); return Page(); }

        await FileGate.WaitAsync(cancellationToken);
        try
        {
            var items = await ReadRequirementsAsync(companyId, cancellationToken);
            if (items.Count >= MaxRecords) { ModelState.AddModelError(string.Empty, "ظرفیت دفتر درخواست‌ها تکمیل شده است."); Requirements = items; MenuReviews = await ReadReviewsAsync(companyId, cancellationToken); return Page(); }
            var now = DateTime.UtcNow;
            items.Add(new RequirementEntry($"REQ-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..21], companyId, Title, FullText, Module, Priority, AcceptanceCriteria, "ثبت‌شده", now, userId,
                [new RequirementHistory("ثبت درخواست", "درخواست توسط کاربر ثبت شد.", now, userId)]) { DueDatePersian = DueDatePersian });
            await WriteJsonAsync(StorePath(companyId, "requests"), items, cancellationToken);
        }
        finally { FileGate.Release(); }
        TempData["RequirementSuccess"] = "درخواست با شناسه یکتا در بایگانی دائمی شرکت ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostChangeStatusAsync(CancellationToken cancellationToken)
    {
        var (auth, companyId, userId) = await AuthorizeCompanyAsync(cancellationToken, true);
        if (auth is not null) return auth;
        var allowed = new[] { "ثبت‌شده", "در حال بررسی", "در حال اجرا", "متوقف", "تکمیل‌شده", "ردشده" };
        if (!allowed.Contains(NewStatus, StringComparer.Ordinal) || string.IsNullOrWhiteSpace(RequirementId)) return BadRequest();
        await FileGate.WaitAsync(cancellationToken);
        try
        {
            var items = await ReadRequirementsAsync(companyId, cancellationToken);
            var index = items.FindIndex(x => x.CompanyId == companyId && x.Id == RequirementId);
            if (index < 0) return NotFound();
            var item = items[index];
            if (item.Status != NewStatus)
            {
                var now = DateTime.UtcNow;
                var history = item.History.ToList();
                history.Add(new RequirementHistory("تغییر وضعیت", $"وضعیت از «{item.Status}» به «{NewStatus}» تغییر کرد.", now, userId));
                items[index] = item with { Status = NewStatus, History = history };
                await WriteJsonAsync(StorePath(companyId, "requests"), items, cancellationToken);
            }
        }
        finally { FileGate.Release(); }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateReviewAsync(CancellationToken cancellationToken)
    {
        var (auth, companyId, _) = await AuthorizeCompanyAsync(cancellationToken, true);
        if (auth is not null) return auth;
        await FileGate.WaitAsync(cancellationToken);
        try
        {
            var items = await ReadReviewsAsync(companyId, cancellationToken);
            var index = items.FindIndex(x => x.Key == ReviewKey);
            if (index < 0) return NotFound();
            var old = items[index];
            if (old.Approved) return BadRequest("تأیید نهایی قفل شده است.");
            items[index] = old with { DataEntry = DataEntry, Workflow = Workflow, AccessControl = AccessControl, Reports = Reports, SecurityAudit = SecurityAudit };
            await WriteJsonAsync(StorePath(companyId, "menu-review"), items, cancellationToken);
        }
        finally { FileGate.Release(); }
        TempData["ReviewSuccess"] = "وضعیت معیارهای آزمون ذخیره شد؛ این مورد هنوز تأیید نهایی نشده است.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveReviewAsync(CancellationToken cancellationToken)
    {
        var (auth, companyId, userId) = await AuthorizeCompanyAsync(cancellationToken, true);
        if (auth is not null) return auth;
        if (!ConfirmApproval) return BadRequest("تأیید صریح لازم است.");
        await FileGate.WaitAsync(cancellationToken);
        try
        {
            var items = await ReadReviewsAsync(companyId, cancellationToken);
            var index = items.FindIndex(x => x.Key == ReviewKey);
            if (index < 0) return NotFound();
            var item = items[index];
            if (item.Approved) return BadRequest("این زیرمنو قبلاً تأیید و قفل شده است.");
            if (!(item.DataEntry && item.Workflow && item.AccessControl && item.Reports && item.SecurityAudit))
                return BadRequest("تا تکمیل همه معیارهای آزمون، تأیید نهایی مجاز نیست.");
            items[index] = item with { Approved = true, ApprovedAtUtc = DateTime.UtcNow, ApprovedBy = userId, ReviewVersion = 1 };
            await WriteJsonAsync(StorePath(companyId, "menu-review"), items, cancellationToken);
        }
        finally { FileGate.Release(); }
        TempData["ReviewSuccess"] = "تأیید نهایی ثبت شد و رکورد این زیرمنو در دوره ممیزی جاری قفل شد.";
        return RedirectToPage();
    }
}
