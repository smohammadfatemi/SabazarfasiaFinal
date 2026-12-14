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
    private string StorePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SabaWorkPortal", "ProjectRequestArchive", CompanyId.ToString(), "requests.json");

    public sealed record StatusChange(
        DateTime ChangedAtUtc, string FromStatus, string ToStatus, string ChangedBy, string? Note);

    public sealed record WorkRequest(
        Guid Id, string Code, string Title, string Description, string Category,
        string Priority, string Status, string RequestedBy, DateTime CreatedAtUtc,
        string? DueDatePersian, string? Recommendation, string? EvidenceUrl,
        IReadOnlyList<StatusChange>? History = null);

    public IReadOnlyList<WorkRequest> Items { get; private set; } = [];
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
        return Page();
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
        return Page();
    }

    public async Task<IActionResult> OnPostSetStatusAsync(Guid id, string status, CancellationToken ct)
    {
        if (!await CanManageAsync(ct)) return Forbid();
        if (!new[] { "Planned", "InProgress", "Blocked", "Completed" }.Contains(status)) return BadRequest();
        StatusNote = Clean(StatusNote, 1000);
        var changedBy = User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        await Gate.WaitAsync(ct);
        try
        {
            var list = await LoadUnlockedAsync(ct);
            var index = list.FindIndex(x => x.Id == id);
            if (index < 0) return NotFound();
            var current = list[index];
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
            return [];
        await using var stream = System.IO.File.OpenRead(StorePath);
        return await JsonSerializer.DeserializeAsync<List<WorkRequest>>(stream, JsonOptions, ct) ?? [];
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
        var now = DateTime.Now;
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
