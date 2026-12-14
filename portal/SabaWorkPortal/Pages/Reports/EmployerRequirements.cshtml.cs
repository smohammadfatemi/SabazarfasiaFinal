using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Reports;

[Authorize]
public sealed class EmployerRequirementsModel(PortalDbContext db, IWebHostEnvironment environment) : PageModel
{
    private static readonly SemaphoreSlim FileGate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private const int MaxRecords = 5000;

    public sealed record RequirementHistory(string Action, string Details, DateTime AtUtc, string Actor);
    public sealed record RequirementEntry(
        string Id, int CompanyId, string Title, string FullText, string Module, string Priority,
        string AcceptanceCriteria, string Status, DateTime CreatedAtUtc, string CreatedBy,
        IReadOnlyList<RequirementHistory> History);

    public IReadOnlyList<RequirementEntry> Requirements { get; private set; } = [];
    public int TotalCount => Requirements.Count;
    public bool CanManageStatus { get; private set; }
    public string? SuccessMessage { get; private set; }
    public string? ErrorMessage { get; private set; }

    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string FullText { get; set; } = "";
    [BindProperty] public string Module { get; set; } = "عمومی";
    [BindProperty] public string Priority { get; set; } = "بالا";
    [BindProperty] public string AcceptanceCriteria { get; set; } = "";
    [BindProperty] public string RequirementId { get; set; } = "";
    [BindProperty] public string NewStatus { get; set; } = "";

    private async Task<bool> IsCompanyMemberAsync(int companyId, string userId, CancellationToken ct) =>
        User.IsInRole("SuperAdmin") || await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct);

    private string StorePath(int companyId)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SabaWorkPortal", "EmployerRequirements");
        Directory.CreateDirectory(root);
        return Path.Combine(root, $"company-{companyId}.json");
    }

    private async Task<List<RequirementEntry>> ReadAsync(int companyId, CancellationToken ct)
    {
        var path = StorePath(companyId);
        if (!System.IO.File.Exists(path)) return [];
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return await JsonSerializer.DeserializeAsync<List<RequirementEntry>>(stream, JsonOptions, ct) ?? [];
    }

    private async Task WriteAsync(int companyId, List<RequirementEntry> items, CancellationToken ct)
    {
        var path = StorePath(companyId);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await JsonSerializer.SerializeAsync(stream, items, JsonOptions, ct);
            System.IO.File.Move(temp, path, true);
        }
        finally
        {
            if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp);
        }
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        await FileGate.WaitAsync(ct);
        try
        {
            Requirements = (await ReadAsync(companyId, ct))
                .Where(x => x.CompanyId == companyId)
                .OrderByDescending(x => x.CreatedAtUtc).ToList();
        }
        finally { FileGate.Release(); }
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null ||
            !await IsCompanyMemberAsync(companyId.Value, userId, cancellationToken)) return Forbid();
        CanManageStatus = User.IsInRole("SuperAdmin") || await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId.Value && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin", cancellationToken);
        await LoadAsync(companyId.Value, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostChangeStatusAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null ||
            !await IsCompanyMemberAsync(companyId.Value, userId, cancellationToken)) return Forbid();

        var isAdmin = User.IsInRole("SuperAdmin") || await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId.Value && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin", cancellationToken);
        if (!isAdmin) return Forbid();

        var allowed = new[] { "ثبت‌شده", "در حال بررسی", "در حال اجرا", "متوقف", "تکمیل‌شده", "ردشده" };
        if (!allowed.Contains(NewStatus, StringComparer.Ordinal) || string.IsNullOrWhiteSpace(RequirementId))
            return BadRequest();

        await FileGate.WaitAsync(cancellationToken);
        try
        {
            var items = await ReadAsync(companyId.Value, cancellationToken);
            var index = items.FindIndex(x => x.CompanyId == companyId.Value && x.Id == RequirementId);
            if (index < 0) return NotFound();

            var item = items[index];
            if (item.Status != NewStatus)
            {
                var now = DateTime.UtcNow;
                var history = item.History.ToList();
                history.Add(new RequirementHistory("تغییر وضعیت", $"وضعیت از «{item.Status}» به «{NewStatus}» تغییر کرد.", now, userId));
                items[index] = item with { Status = NewStatus, History = history };
                await WriteAsync(companyId.Value, items, cancellationToken);
            }
        }
        finally { FileGate.Release(); }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        Title = (Title ?? "").Trim();
        FullText = (FullText ?? "").Trim();
        Module = (Module ?? "عمومی").Trim();
        Priority = (Priority ?? "بالا").Trim();
        AcceptanceCriteria = (AcceptanceCriteria ?? "").Trim();

        if (Title.Length is < 4 or > 180) ModelState.AddModelError(nameof(Title), "عنوان باید بین ۴ تا ۱۸۰ نویسه باشد.");
        if (FullText.Length is < 10 or > 10000) ModelState.AddModelError(nameof(FullText), "شرح کامل باید بین ۱۰ تا ۱۰٬۰۰۰ نویسه باشد.");
        if (Module.Length > 80) ModelState.AddModelError(nameof(Module), "نام بخش حداکثر ۸۰ نویسه است.");
        if (AcceptanceCriteria.Length > 2000) ModelState.AddModelError(nameof(AcceptanceCriteria), "معیار پذیرش حداکثر ۲٬۰۰۰ نویسه است.");
        if (Priority is not ("فوری" or "بالا" or "متوسط" or "عادی")) ModelState.AddModelError(nameof(Priority), "اولویت انتخاب‌شده معتبر نیست.");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null ||
            !await IsCompanyMemberAsync(companyId.Value, userId, cancellationToken)) return Forbid();

        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId.Value, cancellationToken);
            return Page();
        }

        await FileGate.WaitAsync(cancellationToken);
        try
        {
            var items = await ReadAsync(companyId.Value, cancellationToken);
            if (items.Count >= MaxRecords)
            {
                ModelState.AddModelError(string.Empty, "ظرفیت دفتر درخواست‌ها تکمیل شده است؛ مدیر سامانه باید آرشیو را بررسی کند.");
                Requirements = items.OrderByDescending(x => x.CreatedAtUtc).ToList();
                return Page();
            }

            var now = DateTime.UtcNow;
            var entry = new RequirementEntry(
                $"REQ-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..21], companyId.Value, Title, FullText, Module,
                Priority, AcceptanceCriteria, "ثبت‌شده", now, userId,
                [new RequirementHistory("ثبت درخواست", "درخواست توسط کاربر ثبت شد.", now, userId)]);
            items.Add(entry);
            await WriteAsync(companyId.Value, items, cancellationToken);
        }
        finally { FileGate.Release(); }

        TempData["RequirementSuccess"] = "درخواست شما با موفقیت در دفتر دائمی خواسته‌های کارفرما ثبت شد.";
        return RedirectToPage();
    }
}