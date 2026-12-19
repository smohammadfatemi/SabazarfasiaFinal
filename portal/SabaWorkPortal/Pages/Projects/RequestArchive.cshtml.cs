using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Projects;

[Authorize]
public sealed class RequestArchiveModel(ICompanyScope companyScope, PortalDbContext db) : PageModel
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private int CompanyId => companyScope.CompanyId ?? 0;
    private string StoreDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SabaWorkPortal", "ProjectRequestArchive", CompanyId.ToString());
    private string StorePath => Path.Combine(StoreDirectory, "requests.json");
    private string MenuReviewPath => Path.Combine(StoreDirectory, "menu-review.json");

    public sealed record StatusChange(
        DateTime ChangedAtUtc, string FromStatus, string ToStatus, string ChangedBy, string? Note);

    public sealed record WorkRequest(
        Guid Id, string Code, string Title, string Description, string Category,
        string Priority, string Status, string RequestedBy, DateTime CreatedAtUtc,
        string? DueDatePersian, string? Recommendation, string? EvidenceUrl,
        IReadOnlyList<StatusChange>? History = null)
    {
        public string? SearchFindings { get; init; }
        public string? CorrectiveAction { get; init; }
        public string? FinalResult { get; init; }
    }

    public sealed record MenuReviewEntry(string Key, string Group, string Title, string Url, bool DataEntry, bool Workflow, bool AccessControl, bool Reports, bool SecurityAudit, bool Approved, DateTime? ApprovedAtUtc, string ApprovedBy, int ReviewVersion);
    private sealed record MenuSeed(string Key, string Group, string Title, string Url);
    public IReadOnlyList<WorkRequest> Items { get; private set; } = [];
    public IReadOnlyList<MenuReviewEntry> MenuReviews { get; private set; } = [];
    public int ApprovedMenuCount => MenuReviews.Count(x => x.Approved);
    public int MenuPendingCount => Math.Max(0, MenuReviews.Count - ApprovedMenuCount);
    public int MenuApprovalPercent => MenuReviews.Count == 0 ? 0 : (int)Math.Round(ApprovedMenuCount * 100d / MenuReviews.Count);
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public int Total => Items.Count;
    public int Completed => Items.Count(x => x.Status == "Completed");
    public int InProgress => Items.Count(x => x.Status == "InProgress");
    public int Overdue => Items.Count(IsOverdue);
    public int Blocked => Items.Count(x => x.Status == "Blocked");
    public int Pending => Total - Completed;
    public int CompletedPercent => Total == 0 ? 0 : (int)Math.Round(Completed * 100d / Total);
    public int PendingPercent => Total == 0 ? 0 : 100 - CompletedPercent;
    public int OverduePercent => Total == 0 ? 0 : (int)Math.Round(Overdue * 100d / Total);

    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public string Category { get; set; } = "Finance";
    [BindProperty] public string Priority { get; set; } = "High";
    [BindProperty] public string? DueDatePersian { get; set; }
    [BindProperty] public string? Recommendation { get; set; }
    [BindProperty] public string? StatusNote { get; set; }
    [BindProperty] public string? SearchFindings { get; set; }
    [BindProperty] public string? CorrectiveAction { get; set; }
    [BindProperty] public string? FinalResult { get; set; }
    [BindProperty] public string ReviewKey { get; set; } = "";
    [BindProperty] public bool DataEntry { get; set; }
    [BindProperty] public bool Workflow { get; set; }
    [BindProperty] public bool AccessControl { get; set; }
    [BindProperty] public bool Reports { get; set; }
    [BindProperty] public bool SecurityAudit { get; set; }
    [BindProperty] public bool ConfirmApproval { get; set; }

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (CompanyId <= 0) return false;
        if (User.IsInRole("SuperAdmin")) return true;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return false;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(x => x.CompanyId == CompanyId && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin", ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await CanManageAsync(ct)) return Forbid();
        Items = await LoadAsync(ct);
        MenuReviews = await LoadMenuReviewsAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnGetLiveDataAsync(CancellationToken ct)
    {
        var pageResult = await OnGetAsync(ct);
        if (pageResult is not PageResult) return pageResult;
        return new JsonResult(new {
            page = "requests",
            total = Total,
            completed = Completed,
            inProgress = InProgress,
            overdue = Overdue,
            blocked = Blocked,
            pending = Pending,
            completedPercent = CompletedPercent,
            pendingPercent = PendingPercent,
            overduePercent = OverduePercent,
            refreshedAt = DateTime.UtcNow.ToString("o")
        });
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (!await CanManageAsync(ct)) return Forbid();
        Title = (Title ?? "").Trim();
        Description = (Description ?? "").Trim();
        Recommendation = Clean(Recommendation, 2000);
        DueDatePersian = NormalizeDigits(Clean(DueDatePersian, 10));
        if (Title.Length is < 5 or > 180) ModelState.AddModelError(nameof(Title), "عنوان باید بین ۵ تا ۱۸۰ نویسه باشد.");
        if (Description.Length is < 10 or > 5000) ModelState.AddModelError(nameof(Description), "شرح باید بین ۱۰ تا ۵۰۰۰ نویسه باشد.");
        if (!new[] { "Finance", "ERP", "Suggestions", "UX", "Advertising", "Infrastructure", "Other" }.Contains(Category))
            ModelState.AddModelError(nameof(Category), "گروه درخواست معتبر نیست.");
        if (!new[] { "Critical", "High", "Normal", "Low" }.Contains(Priority))
            ModelState.AddModelError(nameof(Priority), "اولویت معتبر نیست.");
        if (!string.IsNullOrWhiteSpace(DueDatePersian) && !IsValidPersianDate(DueDatePersian))
            ModelState.AddModelError(nameof(DueDatePersian), "تاریخ شمسی معتبر نیست؛ سال، ماه، روز و کبیسه بودن اسفند را بررسی کنید.");
        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            Items = await LoadAsync(ct);
        MenuReviews = await LoadMenuReviewsAsync(ct);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        var name = User.Identity?.Name ?? userId;
        await Gate.WaitAsync(ct);
        try
        {
            var list = await LoadUnlockedAsync(ct);
            var item = new WorkRequest(Guid.NewGuid(), $"REQ-{DateTime.UtcNow:yyyyMMdd}-{list.Count + 1:0000}",
                Title, Description, Category, Priority, "Planned", name, DateTime.UtcNow,
                DueDatePersian, Recommendation, null,
                [new StatusChange(DateTime.UtcNow, "", "Planned", name, "ثبت اولیه درخواست")]);
            list.Insert(0, item);
            await SaveUnlockedAsync(list, ct);
            Notice = "درخواست با شناسه " + item.Code + " در بایگانی ثبت شد.";
        }
        finally { Gate.Release(); }
        Items = await LoadAsync(ct);
        MenuReviews = await LoadMenuReviewsAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostSetStatusAsync(Guid id, string status, CancellationToken ct)
    {
        if (!await CanManageAsync(ct)) return Forbid();
        if (!new[] { "Planned", "InProgress", "Blocked", "Completed" }.Contains(status)) return BadRequest();
        if (status == "Completed")
        {
            var completionCandidate = (await LoadAsync(ct)).FirstOrDefault(x => x.Id == id);
            if (completionCandidate is null) return NotFound();
            if (string.IsNullOrWhiteSpace(completionCandidate.SearchFindings) ||
                string.IsNullOrWhiteSpace(completionCandidate.CorrectiveAction) ||
                string.IsNullOrWhiteSpace(completionCandidate.FinalResult))
                return BadRequest("\u0628\u0631\u0627\u06cc \u0628\u0633\u062a\u0646 \u06a9\u0627\u0631\u060c \u062b\u0628\u062a \u062c\u0633\u062a\u200c\u0648\u062c\u0648\u060c \u0627\u0642\u062f\u0627\u0645 \u0627\u0635\u0644\u0627\u062d\u06cc \u0648 \u0646\u062a\u06cc\u062c\u0647 \u0646\u0647\u0627\u06cc\u06cc \u0627\u0644\u0632\u0627\u0645\u06cc \u0627\u0633\u062a.");
        }
        StatusNote = Clean(StatusNote, 1000);
        var changedBy = User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        await Gate.WaitAsync(ct);
        try
        {
            var list = await LoadUnlockedAsync(ct);
            var index = list.FindIndex(x => x.Id == id);
            if (index < 0) return NotFound();
            var current = list[index];
            if (status == "Completed" &&
                (string.IsNullOrWhiteSpace(current.SearchFindings) ||
                 string.IsNullOrWhiteSpace(current.CorrectiveAction) ||
                 string.IsNullOrWhiteSpace(current.FinalResult)))
                return BadRequest("\u0628\u0631\u0627\u06cc \u0628\u0633\u062a\u0646 \u06a9\u0627\u0631\u060c \u062b\u0628\u062a \u062c\u0633\u062a\u200c\u0648\u062c\u0648\u060c \u0627\u0642\u062f\u0627\u0645 \u0627\u0635\u0644\u0627\u062d\u06cc \u0648 \u0646\u062a\u06cc\u062c\u0647 \u0646\u0647\u0627\u06cc\u06cc \u0627\u0644\u0632\u0627\u0645\u06cc \u0627\u0633\u062a.");
            if (!string.Equals(current.Status, status, StringComparison.Ordinal))
            {
                var history = (current.History ?? [])
                    .Append(new StatusChange(DateTime.UtcNow, current.Status, status, changedBy, StatusNote))
                    .ToArray();
                list[index] = current with { Status = status, History = history };
                await SaveUnlockedAsync(list, ct);
            }
        }
        finally { Gate.Release(); }
        Notice = "وضعیت درخواست به‌روزرسانی شد و سابقه تغییر ثبت گردید.";
        Items = await LoadAsync(ct);
        MenuReviews = await LoadMenuReviewsAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateEvidenceAsync(Guid id, CancellationToken ct)
    {
        if (!await CanManageAsync(ct)) return Forbid();
        SearchFindings = Clean(SearchFindings, 5000);
        CorrectiveAction = Clean(CorrectiveAction, 5000);
        FinalResult = Clean(FinalResult, 5000);
        if (string.IsNullOrWhiteSpace(SearchFindings) || SearchFindings.Length < 20)
            ModelState.AddModelError(nameof(SearchFindings), "\u0646\u062a\u0627\u06cc\u062c \u062c\u0633\u062a\u200c\u0648\u062c\u0648 \u0628\u0627\u06cc\u062f \u062f\u0642\u06cc\u0642 \u0648 \u0645\u0633\u062a\u0646\u062f \u0628\u0627\u0634\u062f (\u062d\u062f\u0627\u0642\u0644 Û²Û° \u06a9\u0627\u0631\u0627\u06a9\u062a\u0631).");
        if (string.IsNullOrWhiteSpace(CorrectiveAction) || CorrectiveAction.Length < 10)
            ModelState.AddModelError(nameof(CorrectiveAction), "\u0627\u0642\u062f\u0627\u0645 \u0627\u0635\u0644\u0627\u062d\u06cc \u0627\u0646\u062c\u0627\u0645\u200c\u0634\u062f\u0647 \u0631\u0627 \u0648\u0627\u0636\u062d \u062b\u0628\u062a \u06a9\u0646\u06cc\u062f.");
        if (string.IsNullOrWhiteSpace(FinalResult) || FinalResult.Length < 10)
            ModelState.AddModelError(nameof(FinalResult), "\u0646\u062a\u06cc\u062c\u0647 \u0646\u0647\u0627\u06cc\u06cc \u0648 \u0634\u0648\u0627\u0647\u062f \u0622\u0632\u0645\u0648\u0646 \u0631\u0627 \u062b\u0628\u062a \u06a9\u0646\u06cc\u062f.");
        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            Items = await LoadAsync(ct);
            MenuReviews = await LoadMenuReviewsAsync(ct);
            return Page();
        }

        var actor = User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        await Gate.WaitAsync(ct);
        try
        {
            var list = await LoadUnlockedAsync(ct);
            var index = list.FindIndex(x => x.Id == id);
            if (index < 0) return NotFound();
            var current = list[index];
            list[index] = current with
            {
                SearchFindings = SearchFindings,
                CorrectiveAction = CorrectiveAction,
                FinalResult = FinalResult,
                History = (current.History ?? []).Append(
                    new StatusChange(DateTime.UtcNow, current.Status, current.Status, actor,
                        "\u062b\u0628\u062a/\u0628\u0647\u200c\u0631\u0648\u0632\u0631\u0633\u0627\u0646\u06cc \u06cc\u0627\u0641\u062a\u0647\u200c\u0647\u0627\u060c \u0627\u0642\u062f\u0627\u0645 \u0627\u0635\u0644\u0627\u062d\u06cc \u0648 \u0646\u062a\u06cc\u062c\u0647 \u0646\u0647\u0627\u06cc\u06cc")).ToArray()
            };
            await SaveUnlockedAsync(list, ct);
        }
        finally { Gate.Release(); }

        Notice = "\u0633\u0647 \u0628\u062e\u0634 \u062c\u0633\u062a\u200c\u0648\u062c\u0648\u060c \u0627\u0642\u062f\u0627\u0645 \u0627\u0635\u0644\u0627\u062d\u06cc \u0648 \u0646\u062a\u06cc\u062c\u0647 \u0646\u0647\u0627\u06cc\u06cc \u0630\u062e\u06cc\u0631\u0647 \u0648 \u062f\u0631 \u062a\u0627\u0631\u06cc\u062e\u0686\u0647 \u062b\u0628\u062a \u0634\u062f.";
        Items = await LoadAsync(ct);
        MenuReviews = await LoadMenuReviewsAsync(ct);
        return Page();
    }
    private async Task<List<WorkRequest>> LoadAsync(CancellationToken ct)
    {
        await Gate.WaitAsync(ct);
        try { return await LoadUnlockedAsync(ct); }
        finally { Gate.Release(); }
    }

    private async Task<List<WorkRequest>> LoadUnlockedAsync(CancellationToken ct)
    {
        if (!System.IO.File.Exists(StorePath))
        {
            var initial = CreateEmployerRequirementRegister();
            await SaveUnlockedAsync(initial, ct);
            return initial;
        }
        await using var stream = System.IO.File.OpenRead(StorePath);
        var existing = await JsonSerializer.DeserializeAsync<List<WorkRequest>>(stream, JsonOptions, ct) ?? [];
        var knownCodes = existing.Select(x => x.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingSeeds = CreateEmployerRequirementRegister().Where(x => !knownCodes.Contains(x.Code)).ToList();
        if (missingSeeds.Count > 0)
        {
            existing.AddRange(missingSeeds);
            await SaveUnlockedAsync(existing, ct);
        }
        return existing;
    }


    private static List<WorkRequest> CreateEmployerRequirementRegister()
    {
        var now = DateTime.UtcNow;
        var rows = new (string Title, string Description, string Category, string Priority, string Status, string Acceptance)[]
        {
            ("تطبیق قطعی صورت‌های مالی با گزارش حسابرسی",
             "برای سال‌های مالی ۱۴۰۳ و ۱۴۰۴، گزارش حسابرسی و صورت‌های مالی مرجع مبنای قطعی ارقام باشد. اختلاف فروش، بهای تمام‌شده، سود و تراز سندبه‌سند ریشه‌یابی شود؛ هیچ عدد ساختگی یا ثبت اصلاحی بی‌مدرک انجام نشود و هر قلم به صفحه گزارش، حساب و سند دفتر کل متصل باشد.",
             "Finance", "Critical", "InProgress", "تطبیق یادداشت حسابرسی، گردش حساب و اسناد انبار؛ هر اصلاح نیازمند مدرک و تأیید."),
            ("خواندن و بازبینی PDF گزارش‌های حسابرسی",
             "امکان بارگذاری PDF، نگهداری اصل فایل، OCR، ثبت ارقام با شماره صفحه و واحد ریال، تشخیص سال مالی، هش فایل و نسخه‌بندی؛ مرجع ارقام فقط پس از تأیید بازبین فعال شود.",
             "Finance", "Critical", "Planned", "هش SHA-256، شماره صفحه، نام بازبین و نوع اظهارنظر."),
            ("دفتر حسابداری و انتقال طبقه‌بندی‌شده اطلاعات تدبیر",
             "اسناد تدبیر به تفکیک سال مالی و سرفصل مرتب و قابل جست‌وجو شوند؛ ثبت، ویرایش، تأیید، قطعی‌سازی و گزارش‌ها کامل باشند. انتقال آرشیوی باشد و وابستگی زنده به تدبیر ایجاد نشود.",
             "Finance", "Critical", "Planned", "کنترل شمار اسناد، ردیف‌ها، جمع بدهکار/بستانکار و شناسه منبع."),
            ("اجرای سه سند مرجع صنعتی در همه ماژول‌ها",
             "سه سند مرجع صنعتی بالاترین مرجع طراحی فرم، داده، گردش‌کار، گزارش و داشبورد باشند؛ ردیابی مواد تا محصول و مشتری، BOM نسخه‌بندی‌شده، کنترل کیفیت، ضایعات، دوباره‌کاری و دقت مقدار تا یک گرم رعایت شود.",
             "ERP", "Critical", "Planned", "ماتریس ردیابی بند سند تا فرم، داده، گردش‌کار و آزمون پذیرش."),
            ("رابط کاربری فارسی و تجربه کاربری",
             "رابط راست‌چین، تاریخ شمسی، رنگ روشن سفید و نارنجی، منوهای آکاردئونی، جدول مرتب‌سازی‌پذیر، داشبورد قابل تنظیم و آمادگی چندزبانه؛ بدون نشان هوش مصنوعی.",
             "UX", "High", "Planned", "تاریخ میلادی در رابط عملیاتی نمایش داده نشود؛ دسترس‌پذیری و موبایل آزمون شود."),
            ("دفتر درخواست‌های کارفرما و گزارش شفاف نسخه‌ها",
             "هر خواسته کارفرما در برنامه با شرح، گروه، اولویت، وضعیت، تاریخ شمسی، تاریخچه و معیار پذیرش ثبت شود. هر تغییر فنی نیز در تغییرات و نسخه‌ها با نسخه، شرح، تست و وضعیت واقعی استقرار درج شود؛ ثبت در گفتگو کافی نیست.",
             "Infrastructure", "Critical", "InProgress", "دفتر درخواست‌ها و دفتر نسخه‌ها مستقل و مرتبط باشند و سوابق قبلی نیز ثبت شوند."),
            ("هزینه‌یابی صنعتی در حوزه مالی",
             "هزینه مواد، دستمزد، سربار، ماشین‌آلات، انرژی، توقف، ضایعات، دوباره‌کاری و بسته‌بندی؛ بهای استاندارد و واقعی و انحرافات قابل ردیابی باشد.",
             "Finance", "High", "Planned", "هزینه‌یابی در حوزه مالی باشد و انبار از ماژول مالی مستقل بماند."),
            ("یکپارچگی هویت و سامانه‌های سازمانی",
             "اتصال کنترل‌شده Active Directory، CRM، Issabel و وب‌سرویس‌ها. هیچ نصب یا تغییری روی Admin انجام نشود؛ سرور اصلی فقط Portal با IP 192.168.10.10 است.",
             "Infrastructure", "High", "Planned", "تغییر شبکه، DNS و فایروال فقط با تأیید صریح کارفرما."),
            ("گردش‌کارهای منابع انسانی، نگهداری، پیشنهادها و فروش",
             "گردش‌کار واقعی منابع انسانی، حقوق و احکام، نگهداری پیشگیرانه و اضطراری، تحلیل ریشه‌ای، اقدام اصلاحی، نظام پیشنهادها با تأیید فنی و مدیرعامل، مشتریان و فروش؛ فرم نمایشی پذیرفته نیست.",
             "ERP", "High", "Planned", "مالک، نقش، ورودی، خروجی، کنترل، تأیید و تاریخچه هر فرایند تعریف شود."),
            ("ممیزی کامل منوها و قفل تأیید کارفرما",
             "تمام گروه‌ها و زیرمنوهای پورتال باید در همین برنامه فهرست شوند. برای هر زیرمنو ثبت و ویرایش، گردش‌کار، دسترسی و تفکیک شرکت، گزارش و چاپ، امنیت و ثبت رویداد آزمون شود. پس از تأیید صریح کارفرما، نتیجه و نسخه ممیزی قفل و تاریخچه‌دار بماند.",
             "UX", "Critical", "Planned", "تمام زیرمنوهای فهرست‌شده آزمون و هر مورد فقط پس از تکمیل معیارها تأیید نهایی شود.")
        };

        return rows.Select((row, index) =>
        {
            var status = row.Status;
            var code = $"REQ-1405-{index + 1:0000}";
            var actor = "کارفرما";
            return new WorkRequest(
                Guid.Parse($"e3d4f1a0-0000-4000-9000-{index + 1:000000000000}"),
                code, row.Title, row.Description, row.Category, row.Priority, status,
                actor, now, null, row.Acceptance, null,
                [new StatusChange(now, "", status, actor, "ثبت اولیه از الزامات اعلام‌شده کارفرما")]);
        }).ToList();
    }

    private static readonly string[] MenuCatalogData =
    [
        "میزکار و پایش|میزکار|/","میزکار و پایش|ساخت گزارش|/Reports/Builder","میزکار و پایش|تغییرات و نسخه‌های سامانه|/Reports/Updates","میزکار و پایش|رویدادهای سازمان|/Activity",
        "فروش و مشتریان|نمای کلی مشتریان|/CRM","فروش و مشتریان|دفتر مشتریان|/CRM/Customers","فروش و مشتریان|فرصت‌های فروش|/CRM/Opportunities","فروش و مشتریان|گروه‌های هدف|/CRM/TargetGroups","فروش و مشتریان|کمپین‌های بازاریابی|/CRM/Campaigns","فروش و مشتریان|پیگیری‌های فروش|/CRM/FollowUps","فروش و مشتریان|درخواست‌های قیمت|/CRM/PriceRequests","فروش و مشتریان|پیش‌فاکتورها|/CRM/Quotations","فروش و مشتریان|قالب پیش‌فاکتور|/CRM/QuotationTemplate","فروش و مشتریان|گزارش فروش|/CRM/SalesReport","فروش و مشتریان|مرکز تماس|/CRM/Calls",
        "خدمات فناوری اطلاعات|درخواست‌های من|/Requests","خدمات فناوری اطلاعات|ثبت درخواست جدید|/Requests/New","خدمات فناوری اطلاعات|میز کارشناسان|/Technician","خدمات فناوری اطلاعات|گزارش کارشناسان|/Technician/Reports","خدمات فناوری اطلاعات|رخدادهای امنیتی و رمز عبور|/Activity?Category=security","خدمات فناوری اطلاعات|آرشیو جداگانه لاگ‌ها|/Activity/Archive",
        "پروژه‌ها و وظایف|پروژه‌ها|/Projects","پروژه‌ها و وظایف|میز وظایف|/Projects/TaskDesk","پروژه‌ها و وظایف|گزارش پروژه‌ها|/Projects/Report","پروژه‌ها و وظایف|نقشه راه توسعه|/Projects/Roadmap","پروژه‌ها و وظایف|دفتر درخواست‌ها و ممیزی پورتال|/Projects/RequestArchive",
        "منابع انسانی و پرسنلی|فهرست و پرونده کارکنان|/Personnel","منابع انسانی و پرسنلی|فیش حقوقی و آرشیو پرداخت|/Personnel/Payroll","منابع انسانی و پرسنلی|احکام و سوابق استخدامی|/Personnel/Orders","منابع انسانی و پرسنلی|مرخصی و کاردکس|/Personnel/Leave",
        "بهبود مستمر و نظام پیشنهادها|میزکار و پایش|/Suggestions","بهبود مستمر و نظام پیشنهادها|ثبت پیشنهاد جدید|/Suggestions/Submit","بهبود مستمر و نظام پیشنهادها|پیشنهادهای من|/Suggestions/My","بهبود مستمر و نظام پیشنهادها|کارتابل ارزیابی کمیته|/Suggestions/Committee","بهبود مستمر و نظام پیشنهادها|برنامه‌ریزی و اجرای پایلوت|/Suggestions/Pilots","بهبود مستمر و نظام پیشنهادها|استقرار و اثربخشی|/Suggestions/Implementation","بهبود مستمر و نظام پیشنهادها|تأیید مالی و پاداش|/Suggestions/Finance","بهبود مستمر و نظام پیشنهادها|گزارش‌ها و شاخص‌ها|/Suggestions/Reports","بهبود مستمر و نظام پیشنهادها|سیاست و تنظیمات|/Suggestions/Settings",
        "تولید و عملیات|داشبورد تولید|/Manufacturing","تولید و عملیات|مهندسی محصول و BOM|/Manufacturing/Engineering","تولید و عملیات|برنامه و دستور تولید|/Manufacturing/Orders","تولید و عملیات|اجرای عملیات تولید|/Manufacturing/Execution","تولید و عملیات|ردیابی مواد و محصول|/Manufacturing/Traceability","تولید و عملیات|اقدام اصلاحی و اثربخشی|/Manufacturing/Improvement",
        "حسابداری و امور مالی|داشبورد مالی|/Finance","حسابداری و امور مالی|اسناد حسابداری|/Finance/Journals","حسابداری و امور مالی|دفتر کل|/Finance/Ledger","حسابداری و امور مالی|تراز آزمایشی|/Finance/TrialBalance","حسابداری و امور مالی|تحلیل نسبت‌های مالی|/Finance/Ratios","حسابداری و امور مالی|صورت‌های مالی|/Finance/Statements","حسابداری و امور مالی|بودجه و انحراف عملکرد|/Finance/Budgets","حسابداری و امور مالی|پرداخت‌ها و بدهی‌ها|/Finance/Payables","حسابداری و امور مالی|بهای تمام‌شده و حسابداری صنعتی|/Finance/Costing","حسابداری و امور مالی|سرفصل‌ها و اطلاعات پایه|/Finance/Setup","حسابداری و امور مالی|یکپارچه‌سازی مالی تدبیر|/Finance/Tadbir","حسابداری و امور مالی|اسناد تاریخی تدبیر|/Finance/ImportedDocuments",
        "انبار و دارایی‌ها|تدارکات و خرید|/Procurement/Suppliers","انبار و دارایی‌ها|درخواست‌های خرید|/Procurement/Requests","انبار و دارایی‌ها|استعلام بها و مقایسه پیشنهادها|/Procurement/Quotations","انبار و دارایی‌ها|سفارش‌های خرید|/Procurement/Orders","انبار و دارایی‌ها|فاکتور تأمین‌کنندگان و تطبیق مالی|/Procurement/Invoices","انبار و دارایی‌ها|رسید کالا و ورود به انبار|/Procurement/Receipts","انبار و دارایی‌ها|انبار و موجودی|/Warehouse","انبار و دارایی‌ها|دفتر تجهیزات و اموال|/Equipment","انبار و دارایی‌ها|بانک دارایی‌ها|/Maintenance/Assets","انبار و دارایی‌ها|برنامه نگهداری PM|/Maintenance/Plans","انبار و دارایی‌ها|درخواست خرابی و دستورکار|/Maintenance/WorkOrders","انبار و دارایی‌ها|قطعات یدکی و مصرف انبار|/Maintenance/SpareParts","انبار و دارایی‌ها|نفرساعت و توقف تجهیزات|/Maintenance/LaborDowntime","انبار و دارایی‌ها|تحلیل علت ریشه‌ای|/Maintenance/Rca","انبار و دارایی‌ها|اقدامات اصلاحی و پیشگیرانه|/Maintenance/Capa","انبار و دارایی‌ها|تأیید بازگشت به سرویس|/Maintenance/ReturnToService",
        "پیام‌رسان‌ها و ارتباطات|پیام‌رسان داخلی|/Messages","پیام‌رسان‌ها و ارتباطات|اعلان‌های سازمانی|/Notifications","پیام‌رسان‌ها و ارتباطات|یادداشت و یادآوری|/Notes","پیام‌رسان‌ها و ارتباطات|تاریخچه فعالیت|/Activity","پیام‌رسان‌ها و ارتباطات|دبیرخانه و مکاتبات|/Correspondence",
        "مدیریت سازمان|مرکز اتصال و یکپارچه‌سازی|/Admin/Integrations","مدیریت سازمان|کاربران و عضویت‌ها|/Admin/Memberships","مدیریت سازمان|مدیریت گذرواژه کاربران|/Admin/PasswordManagement","مدیریت سازمان|گروه‌ها و تیم‌های سازمانی|/Admin/UserGroups","مدیریت سازمان|نقش‌ها و دسترسی منوها|/Admin/RolePermissions","مدیریت سازمان|تنظیمات ظاهر و لوگو|/Admin/Branding",
        "حساب کاربری|پروفایل من|/Profile","حساب کاربری|تغییر گذرواژه|/Account/ChangePassword","حساب کاربری|انتخاب شرکت فعال|/Companies/Select"
    ];

    private static List<MenuSeed> GetMenuCatalog() => MenuCatalogData.Select(line =>
    {
        var parts = line.Split('|');
        // Stable key is based on menu group + route, never list order or display text.
        return new MenuSeed($"{parts[0]}::{parts[2]}", parts[0], parts[1], parts[2]);
    }).ToList();

    private async Task<List<MenuReviewEntry>> LoadMenuReviewsUnlockedAsync(CancellationToken ct)
    {
        List<MenuReviewEntry> saved = [];
        if (System.IO.File.Exists(MenuReviewPath))
        {
            await using var stream = System.IO.File.OpenRead(MenuReviewPath);
            saved = await JsonSerializer.DeserializeAsync<List<MenuReviewEntry>>(stream, JsonOptions, ct) ?? [];
        }
        var byKey = saved.GroupBy(x => x.Key).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.ReviewVersion).First(), StringComparer.Ordinal);
        return GetMenuCatalog().Select(seed => byKey.TryGetValue(seed.Key, out var old) ? old :
            new MenuReviewEntry(seed.Key, seed.Group, seed.Title, seed.Url, false, false, false, false, false, false, null, "", 1)).ToList();
    }

    private async Task<List<MenuReviewEntry>> LoadMenuReviewsAsync(CancellationToken ct)
    {
        await Gate.WaitAsync(ct);
        try
        {
            var rows = await LoadMenuReviewsUnlockedAsync(ct);
            if (!System.IO.File.Exists(MenuReviewPath)) await SaveMenuReviewsUnlockedAsync(rows, ct);
            return rows;
        }
        finally { Gate.Release(); }
    }

    private async Task SaveMenuReviewsUnlockedAsync(List<MenuReviewEntry> rows, CancellationToken ct)
    {
        Directory.CreateDirectory(StoreDirectory);
        var temp = MenuReviewPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await JsonSerializer.SerializeAsync(stream, rows, JsonOptions, ct);
            System.IO.File.Move(temp, MenuReviewPath, true);
        }
        finally { if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp); }
    }

    public async Task<IActionResult> OnPostSaveMenuReviewAsync(CancellationToken ct)
    {
        if (!await CanManageAsync(ct)) return Forbid();
        await Gate.WaitAsync(ct);
        try
        {
            var rows = await LoadMenuReviewsUnlockedAsync(ct);
            var index = rows.FindIndex(x => x.Key == ReviewKey);
            if (index < 0) return NotFound();
            if (rows[index].Approved) return BadRequest("تأیید نهایی قفل شده است.");
            rows[index] = rows[index] with { DataEntry = DataEntry, Workflow = Workflow, AccessControl = AccessControl, Reports = Reports, SecurityAudit = SecurityAudit };
            await SaveMenuReviewsUnlockedAsync(rows, ct);
        }
        finally { Gate.Release(); }
        Notice = "معیارهای آزمون ذخیره شد؛ زیرمنو هنوز تأیید نهایی نشده است.";
        Items = await LoadAsync(ct);
        MenuReviews = await LoadMenuReviewsAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostApproveMenuReviewAsync(CancellationToken ct)
    {
        if (!await CanManageAsync(ct)) return Forbid();
        if (!ConfirmApproval) return BadRequest("تأیید صریح کارفرما لازم است.");
        var actor = User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        await Gate.WaitAsync(ct);
        try
        {
            var rows = await LoadMenuReviewsUnlockedAsync(ct);
            var index = rows.FindIndex(x => x.Key == ReviewKey);
            if (index < 0) return NotFound();
            var row = rows[index];
            if (row.Approved) return BadRequest("این زیرمنو قبلاً تأیید و قفل شده است.");
            if (!(row.DataEntry && row.Workflow && row.AccessControl && row.Reports && row.SecurityAudit))
                return BadRequest("تا تکمیل تمام معیارهای آزمون، تأیید نهایی ممکن نیست.");
            rows[index] = row with { Approved = true, ApprovedAtUtc = DateTime.UtcNow, ApprovedBy = actor };
            await SaveMenuReviewsUnlockedAsync(rows, ct);
        }
        finally { Gate.Release(); }
        Notice = "تأیید نهایی ثبت شد و این زیرمنو در دوره ممیزی جاری قفل شد.";
        Items = await LoadAsync(ct);
        MenuReviews = await LoadMenuReviewsAsync(ct);
        return Page();
    }

    private async Task SaveUnlockedAsync(List<WorkRequest> list, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
        var temp = StorePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await JsonSerializer.SerializeAsync(stream, list, JsonOptions, ct);
            System.IO.File.Move(temp, StorePath, true);
        }
        finally { if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp); }
    }

    private static bool IsValidPersianDate(string value)
    {
        if (!Regex.IsMatch(value, @"^1[34][0-9]{2}/(0[1-9]|1[0-2])/(0[1-9]|[12][0-9]|3[01])$"))
            return false;
        var parts = value.Split('/');
        if (!int.TryParse(parts[0], out var year) ||
            !int.TryParse(parts[1], out var month) ||
            !int.TryParse(parts[2], out var day))
            return false;
        try
        {
            _ = new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static bool IsOverdue(WorkRequest item)
    {
        if (item.Status == "Completed" || string.IsNullOrWhiteSpace(item.DueDatePersian)) return false;
        var pc = new PersianCalendar();
        var now = PersianFiscalCalendar.TehranNow(DateTime.UtcNow);
        var today = $"{pc.GetYear(now):0000}/{pc.GetMonth(now):00}/{pc.GetDayOfMonth(now):00}";
        return string.CompareOrdinal(item.DueDatePersian, today) < 0;
    }

    private static string? Clean(string? value, int max)
    {
        var cleaned = (value ?? "").Trim();
        return cleaned.Length == 0 ? null : cleaned[..Math.Min(cleaned.Length, max)];
    }

    private static string? NormalizeDigits(string? value)
    {
        if (value is null) return null;
        const string fa = "۰۱۲۳۴۵۶۷۸۹";
        const string ar = "٠١٢٣٤٥٦٧٨٩";
        var chars = value.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            var index = fa.IndexOf(chars[i]);
            if (index < 0) index = ar.IndexOf(chars[i]);
            if (index >= 0) chars[i] = (char)('0' + index);
        }
        return new string(chars);
    }
}
