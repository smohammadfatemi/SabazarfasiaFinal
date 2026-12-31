using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Notes;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string Body { get; set; } = "";
    [BindProperty] public string? ReminderLocal { get; set; }
    [BindProperty] public int? ReminderOffsetMinutes { get; set; }
    [BindProperty(SupportsGet = true)] public string Filter { get; set; } = "all";
    public IReadOnlyList<NoteRow> Items { get; private set; } = [];
    public int OpenCount { get; private set; }
    public int DueCount { get; private set; }
    public sealed record NoteRow(int Id, string Title, string Body, DateTime? ReminderAtUtc, bool IsCompleted, DateTime CreatedAtUtc);

    private async Task<string?> GetActiveUserIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return null;
        if (User.IsInRole("SuperAdmin")) return userId;
        var active = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive);
        return active ? userId : null;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = await GetActiveUserIdAsync();
        if (userId is null) return Forbid();
        var now = DateTime.UtcNow;
        var query = db.Notes.AsNoTracking().Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == userId);
        OpenCount = await query.CountAsync(x => !x.IsCompleted, cancellationToken);
        DueCount = await query.CountAsync(x => !x.IsCompleted && x.ReminderAtUtc != null && x.ReminderAtUtc <= now, cancellationToken);
        Filter = Filter is "open" or "completed" or "due" ? Filter : "all";
        query = Filter switch
        {
            "open" => query.Where(x => !x.IsCompleted),
            "completed" => query.Where(x => x.IsCompleted),
            "due" => query.Where(x => !x.IsCompleted && x.ReminderAtUtc != null && x.ReminderAtUtc <= now),
            _ => query
        };
        Items = await query.OrderBy(x => x.IsCompleted)
            .ThenBy(x => x.ReminderAtUtc == null)
            .ThenBy(x => x.ReminderAtUtc)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Take(100)
            .Select(x => new NoteRow(x.Id, x.Title, x.Body, x.ReminderAtUtc, x.IsCompleted, x.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        var userId = await GetActiveUserIdAsync();
        if (userId is null) return Forbid();
        Title = Title.Trim();
        Body = Body.Trim();
        if (Title.Length is < 1 or > 160) ModelState.AddModelError(nameof(Title), "عنوان باید بین ۱ تا ۱۶۰ نویسه باشد.");
        if (Body.Length > 4000) ModelState.AddModelError(nameof(Body), "متن یادداشت حداکثر ۴۰۰۰ نویسه است.");
        DateTime? reminderUtc = null;
        if (!string.IsNullOrWhiteSpace(ReminderLocal))
        {
            if (!DateTime.TryParseExact(ReminderLocal, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var localReminder))
                ModelState.AddModelError(nameof(ReminderLocal), "تاریخ یادآوری معتبر نیست.");
            else if (ReminderOffsetMinutes is null or < -840 or > 840)
                ModelState.AddModelError(nameof(ReminderLocal), "منطقه زمانی مرورگر معتبر نیست؛ صفحه را تازه‌سازی کنید و دوباره تلاش کنید.");
            else
                reminderUtc = DateTime.SpecifyKind(localReminder, DateTimeKind.Unspecified)
                    .AddMinutes(ReminderOffsetMinutes.Value);
        }
        if (!ModelState.IsValid) return await OnGetAsync(cancellationToken);

        db.Notes.Add(new PortalNote
        {
            CompanyId = db.CurrentCompanyId!.Value,
            UserId = userId,
            Title = Title,
            Body = Body,
            ReminderAtUtc = reminderUtc,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        TempData["NoteMessage"] = "یادداشت ذخیره شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, CancellationToken cancellationToken)
    {
        var userId = await GetActiveUserIdAsync();
        if (userId is null) return Forbid();
        var note = await db.Notes.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
        if (note is null) return NotFound();
        note.IsCompleted = !note.IsCompleted;
        note.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var userId = await GetActiveUserIdAsync();
        if (userId is null) return Forbid();
        var note = await db.Notes.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
        if (note is null) return NotFound();
        db.Notes.Remove(note);
        await db.SaveChangesAsync(cancellationToken);
        TempData["NoteMessage"] = "یادداشت حذف شد.";
        return RedirectToPage();
    }
}
