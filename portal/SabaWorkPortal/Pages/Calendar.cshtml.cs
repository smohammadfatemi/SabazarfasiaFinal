using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages;

public sealed class CalendarModel(PortalDbContext db) : PageModel
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(12) };
    private static readonly ConcurrentDictionary<string, (DateTime Expires, Dictionary<string, List<CalendarEvent>> Data)> Cache = new();

    public sealed record CalendarEvent(string Description, [property: JsonPropertyName("is_holiday")] bool IsHoliday);
    private sealed class HolidayResponse
    {
        [JsonPropertyName("events")] public List<HolidayEvent>? Events { get; set; }
    }
    private sealed class HolidayEvent
    {
        [JsonPropertyName("description")] public string? Description { get; set; }
        [JsonPropertyName("is_holiday")] public bool IsHoliday { get; set; }
    }

    [BindProperty] public string ReminderDate { get; set; } = "";
    [BindProperty] public string ReminderTime { get; set; } = "";
    [BindProperty] public string ReminderText { get; set; } = "";
    [BindProperty] public int ReminderOffsetMinutes { get; set; }
    [BindProperty] public int ReminderId { get; set; }

    private async Task<string?> ActiveUserAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return null;
        if (User.IsInRole("SuperAdmin")) return userId;
        return await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct) ? userId : null;
    }

    public async Task<IActionResult> OnGetEventsAsync(int year, int month, CancellationToken ct)
    {
        if (year is < 1300 or > 1500 || month is < 1 or > 12) return BadRequest();
        var key = $"{year}-{month:00}";
        if (Cache.TryGetValue(key, out var cached) && cached.Expires > DateTime.UtcNow)
            return new JsonResult(new { events = cached.Data });

        var calendar = new PersianCalendar();
        var days = calendar.GetDaysInMonth(year, month);
        var results = new ConcurrentDictionary<string, List<CalendarEvent>>();
        using var gate = new SemaphoreSlim(5, 5);
        var jobs = Enumerable.Range(1, days).Select(async day =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var response = await Http.GetFromJsonAsync<HolidayResponse>(
                    $"https://holidayapi.ir/jalali/{year}/{month}/{day}", ct);
                results[$"{year}-{month:00}-{day:00}"] = (response?.Events ?? [])
                    .Where(x => !string.IsNullOrWhiteSpace(x.Description))
                    .Select(x => new CalendarEvent(x.Description!, x.IsHoliday)).ToList();
            }
            catch { results[$"{year}-{month:00}-{day:00}"] = []; }
            finally { gate.Release(); }
        });
        await Task.WhenAll(jobs);
        var data = results.ToDictionary(x => x.Key, x => x.Value);
        Cache[key] = (DateTime.UtcNow.AddHours(12), data);
        return new JsonResult(new { events = data });
    }

    public async Task<IActionResult> OnGetNotesAsync(CancellationToken ct)
    {
        var userId = await ActiveUserAsync(ct);
        if (userId is null) return Unauthorized();
        var notes = await db.Notes.AsNoTracking()
            .Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == userId && x.ReminderAtUtc != null)
            .OrderBy(x => x.ReminderAtUtc).Take(500)
            .Select(x => new { x.Id, x.Title, x.Body, x.ReminderAtUtc, x.IsCompleted })
            .ToListAsync(ct);
        return new JsonResult(new { notes });
    }

    public async Task<IActionResult> OnPostReminderAsync(CancellationToken ct)
    {
        var userId = await ActiveUserAsync(ct);
        if (userId is null) return Unauthorized();
        var text = (ReminderText ?? "").Trim();
        if (text.Length is < 1 or > 4000) return BadRequest(new { success = false, message = "متن یادآوری باید بین ۱ تا ۴۰۰۰ نویسه باشد." });
        if (ReminderOffsetMinutes is < -840 or > 840) return BadRequest(new { success = false, message = "منطقه زمانی نامعتبر است." });
        if (!DateTime.TryParseExact(ReminderTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return BadRequest(new { success = false, message = "ساعت یادآوری معتبر نیست." });
        var dateParts = (ReminderDate ?? "").Split('-');
        if (dateParts.Length != 3 || !int.TryParse(dateParts[0], out var jy) || !int.TryParse(dateParts[1], out var jm) || !int.TryParse(dateParts[2], out var jd))
            return BadRequest(new { success = false, message = "تاریخ شمسی معتبر نیست." });
        DateTime local;
        try { local = new PersianCalendar().ToDateTime(jy, jm, jd, time.Hour, time.Minute, 0, 0); }
        catch (ArgumentOutOfRangeException) { return BadRequest(new { success = false, message = "تاریخ شمسی معتبر نیست." }); }
        var localToday = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(-ReminderOffsetMinutes));
        if (DateOnly.FromDateTime(local) < localToday)
            return BadRequest(new { success = false, message = "\u0627\u0645\u06a9\u0627\u0646 \u062b\u0628\u062a \u06cc\u0627\u062f\u0622\u0648\u0631\u06cc \u0628\u0631\u0627\u06cc \u0631\u0648\u0632\u0647\u0627\u06cc \u06af\u0630\u0634\u062a\u0647 \u0648\u062c\u0648\u062f \u0646\u062f\u0627\u0631\u062f." });
        var reminderUtc = DateTime.SpecifyKind(local, DateTimeKind.Unspecified).AddMinutes(ReminderOffsetMinutes);
        if (reminderUtc <= DateTime.UtcNow) return BadRequest(new { success = false, message = "زمان یادآوری باید در آینده باشد." });
        db.Notes.Add(new PortalNote
        {
            CompanyId = db.CurrentCompanyId!.Value,
            UserId = userId,
            Title = text.Length <= 160 ? text : text[..160],
            Body = text,
            ReminderAtUtc = reminderUtc,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return new JsonResult(new { success = true });
    }    public async Task<IActionResult> OnPostDeleteReminderAsync(CancellationToken ct)
    {
        var userId = await ActiveUserAsync(ct);
        if (userId is null) return Unauthorized();
        if (ReminderId <= 0) return BadRequest(new { success = false });

        var note = await db.Notes.FirstOrDefaultAsync(x =>
            x.Id == ReminderId &&
            x.CompanyId == db.CurrentCompanyId &&
            x.UserId == userId &&
            x.ReminderAtUtc != null, ct);

        if (note is null) return NotFound(new { success = false });

        db.Notes.Remove(note);
        await db.SaveChangesAsync(ct);
        return new JsonResult(new { success = true, id = ReminderId });
    }
}
