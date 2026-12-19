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
    [BindProperty] public string Frequency { get; set; } = "Daily";
    [BindProperty] public int Interval { get; set; } = 1;
    [BindProperty] public TimeOnly RunAt { get; set; } = new(2, 0);

    public async Task OnGetAsync()
    {
        Schedules = await scheduler.ReadSchedulesAsync();
        History = await scheduler.ReadHistoryAsync();
        DatabaseEnabled = Schedules.First(x => x.Kind == PortalBackupKind.Database).Enabled;
        ApplicationEnabled = Schedules.First(x => x.Kind == PortalBackupKind.Application).Enabled;
        LogsEnabled = Schedules.First(x => x.Kind == PortalBackupKind.Logs).Enabled;
        TextDocumentsEnabled = Schedules.First(x => x.Kind == PortalBackupKind.TextDocuments).Enabled;
        Frequency = Schedules[0].Frequency;
        Interval = Schedules[0].Interval;
        RunAt = Schedules[0].RunAt;
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        try
        {
            if (Interval is < 1 or > 31 || Frequency is not ("Daily" or "Weekly" or "Monthly"))
                throw new InvalidOperationException("تناوب یا فاصله زمانی معتبر نیست.");
            await scheduler.SaveSchedulesAsync(new[]
            {
                new PortalBackupSchedule(PortalBackupKind.Database, DatabaseEnabled, Frequency, Interval, RunAt),
                new PortalBackupSchedule(PortalBackupKind.Application, ApplicationEnabled, Frequency, Interval, RunAt),
                new PortalBackupSchedule(PortalBackupKind.Logs, LogsEnabled, Frequency, Interval, RunAt),
                new PortalBackupSchedule(PortalBackupKind.TextDocuments, TextDocumentsEnabled, Frequency, Interval, RunAt)
            });
            Notice = "تنظیمات ذخیره شد. اجرای زمان‌بندی‌شده فقط برای انواع فعال انجام می‌شود.";
        }
        catch (Exception ex) { Error = ex.Message; }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRunAsync(string kind)
    {
        if (!Enum.TryParse<PortalBackupKind>(kind, true, out var parsed)) return BadRequest();
        try { await scheduler.RunManualAsync(parsed); Notice = $"پشتیبان‌گیری {parsed} با موفقیت انجام شد."; }
        catch (Exception ex) { Error = ex.Message; }
        return RedirectToPage();
    }
}
