[Reading 82 lines from start (total: 82 lines, 0 remaining)]

using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class PayrollModel(PortalDbContext db, TadbirPayrollArchiveService archive) : PageModel
{
    public IReadOnlyList<PayrollArchivePeriod> Periods { get; private set; } = [];
    public IReadOnlyList<PayrollArchiveSlip> Slips { get; private set; } = [];
    public PayrollArchiveHeader? SelectedSlip { get; private set; }
    public IReadOnlyList<PayrollArchiveLine> Lines { get; private set; } = [];
    public DateTime? SelectedDate { get; private set; }
    public bool ArchiveConfigured => archive.IsConfigured;
    public bool CanManage { get; private set; }
    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(DateTime? date, int? code, int? personId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        var hasAccess = User.IsInRole("SuperAdmin") ||
            (companyId is > 0 && !string.IsNullOrWhiteSpace(userId) &&
             await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking().AnyAsync(x =>
                 x.UserId == userId && x.CompanyId == companyId && x.IsActive &&
                 (x.Role == "CompanyAdmin" || x.Role == "HRManager"), cancellationToken));
        if (!hasAccess || companyId is null or <= 0) return Forbid();
        CanManage = true;
        if (!archive.IsConfigured)
        {
            ErrorMessage = "اتصال آرشیو حقوق روی سرور پیکربندی نشده است.";
            return Page();
        }

        try
        {
            Periods = await archive.GetPeriodsAsync(cancellationToken);
            if (Periods.Count == 0) return Page();
            var requested = date?.Date;
            SelectedDate = requested is not null && Periods.Any(x => x.PayDate.Date == requested.Value)
                ? requested.Value : Periods[0].PayDate.Date;
            Slips = await archive.GetSlipsAsync(SelectedDate.Value, cancellationToken);
            if (code is > 0 && personId is > 0)
            {
                var slip = await archive.GetSlipAsync(SelectedDate.Value, code.Value, personId.Value, cancellationToken);
                if (slip is null) return NotFound();
                SelectedSlip = slip.Value.Header;
                Lines = slip.Value.Lines;
            }
        }
        catch
        {
            ErrorMessage = "خواندن آرشیو حقوق انجام نشد. دسترسی فقط‌خواندنی SQL و وضعیت پایگاه آرشیوی بررسی شود.";
        }
        return Page();
    }

    public string PersianDate(DateTime? date)
    {
        if (date is null) return "—";
        var pc = new PersianCalendar();
        var value = date.Value;
        return $"{pc.GetYear(value):0000}/{pc.GetMonth(value):00}/{pc.GetDayOfMonth(value):00}";
    }

    public string Money(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("fa-IR"));

    public string TypeLabel(int type) => type switch
    {
        1 or 7 => "مزایا",
        2 or 8 => "کسورات ثبت‌شده",
        4 => "هزینه سهم کارفرما",
        6 => "کسورات (نوع ۶)",
        _ => $"نوع {type}؛ طبقه‌بندی نشده"
    };
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]

Note: you've used 90% of this month's Desktop Commander usage. Visit https://mcp.desktopcommander.app/ to learn more about usage and resets.