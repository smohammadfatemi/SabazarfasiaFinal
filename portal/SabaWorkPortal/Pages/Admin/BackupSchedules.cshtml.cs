using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Admin;

[Authorize(Roles = "SuperAdmin")]
public sealed class BackupSchedulesModel(PortalBackupScheduleHostedService scheduler) : PageModel
{
    public IReadOnlyList<PortalBackupSchedule> Schedules { get; private set; } = [];
    public IReadOnlyList<PortalBackupRun> History { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }

    [BindProperty] public bool DatabaseEnabled { get; set; }
    [BindProperty] public bool ApplicationEnabled { get; set; }
    [BindProperty] public bool LogsEnabled { get; set; }
    [BindProperty] public bool TextDocumentsEnabled { get; set; }

    [BindProperty] public string DatabaseFrequency { get; set; } = "Daily";
    [BindProperty] public string ApplicationFrequency { get; set; } = "Daily";
    [BindProperty] public string LogsFrequency { get; set; } = "Daily";
    [BindProperty] public string TextDocumentsFrequency { get; set; } = "Daily";
    [BindProperty] public int DatabaseInterval { get; set; } = 1;
    [BindProperty] public int ApplicationInterval { get; set; } = 1;
    [BindProperty] public int LogsInterval { get; set; } = 1;
    [BindProperty] public int TextDocumentsInterval { get; set; } = 1;
    [BindProperty] public TimeOnly DatabaseRunAt { get; set; } = new(2, 0);
    [BindProperty] public TimeOnly ApplicationRunAt { get; set; } = new(2, 15);
    [BindProperty] public TimeOnly LogsRunAt { get; set; } = new(2, 30);
    [BindProperty] public TimeOnly TextDocumentsRunAt { get; set; } = new(2, 45);

    public static string FormatJalali(DateTimeOffset utc)
    {
        var local = utc.ToLocalTime().DateTime;
        var calendar = new PersianCalendar();
        return calendar.GetYear(local).ToString("D4") + "/" + calendar.GetMonth(local).ToString("D2") + "/" + calendar.GetDayOfMonth(local).ToString("D2") + " " + local.ToString("HH:mm");
    }

    public async Task OnGetAsync()
    {
        Schedules = await scheduler.ReadSchedulesAsync();
        History = await scheduler.ReadHistoryAsync();
        var db = Schedules.First(x => x.Kind == PortalBackupKind.Database);
        var app = Schedules.First(x => x.Kind == PortalBackupKind.Application);
        var logs = Schedules.First(x => x.Kind == PortalBackupKind.Logs);
        var docs = Schedules.First(x => x.Kind == PortalBackupKind.TextDocuments);
        DatabaseEnabled = db.Enabled; DatabaseFrequency = db.Frequency; DatabaseInterval = db.Interval; DatabaseRunAt = db.RunAt;
        ApplicationEnabled = app.Enabled; ApplicationFrequency = app.Frequency; ApplicationInterval = app.Interval; ApplicationRunAt = app.RunAt;
        LogsEnabled = logs.Enabled; LogsFrequency = logs.Frequency; LogsInterval = logs.Interval; LogsRunAt = logs.RunAt;
        TextDocumentsEnabled = docs.Enabled; TextDocumentsFrequency = docs.Frequency; TextDocumentsInterval = docs.Interval; TextDocumentsRunAt = docs.RunAt;
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        try
        {
            var schedules = new[]
            {
                new PortalBackupSchedule(PortalBackupKind.Database, DatabaseEnabled, DatabaseFrequency, DatabaseInterval, DatabaseRunAt),
                new PortalBackupSchedule(PortalBackupKind.Application, ApplicationEnabled, ApplicationFrequency, ApplicationInterval, ApplicationRunAt),
                new PortalBackupSchedule(PortalBackupKind.Logs, LogsEnabled, LogsFrequency, LogsInterval, LogsRunAt),
                new PortalBackupSchedule(PortalBackupKind.TextDocuments, TextDocumentsEnabled, TextDocumentsFrequency, TextDocumentsInterval, TextDocumentsRunAt)
            };
            await scheduler.SaveSchedulesAsync(schedules);
            Notice = "تنظیمات مستقل زمان‌بندی هر چهار نوع پشتیبان‌گیری ذخیره شد.";
        }
        catch (Exception ex) { Error = ex.Message; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRunAsync(string kind)
    {
        if (!Enum.TryParse<PortalBackupKind>(kind, true, out var parsed)) return BadRequest();
        try { await scheduler.RunManualAsync(parsed); Notice = $"اجرای دستی {parsed} با موفقیت پایان یافت."; }
        catch (Exception ex) { Error = ex.Message; }
        return RedirectToPage();
    }
}
