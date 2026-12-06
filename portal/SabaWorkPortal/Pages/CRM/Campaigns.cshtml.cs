using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed partial class CampaignsModel(PortalDbContext db) : PageModel
{
    public sealed record GroupOption(int Id, string Name);
    public sealed record CampaignRow(int Id, string Name, string GroupName, CrmCampaignChannel Channel,
        CrmCampaignStatus Status, decimal? Budget, string? CurrencyCode, DateTime? ScheduledAtUtc, DateTime UpdatedAtUtc);
    public IReadOnlyList<GroupOption> Groups { get; private set; } = [];
    public IReadOnlyList<CampaignRow> Campaigns { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public int TargetGroupId { get; set; }
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public CrmCampaignChannel Channel { get; set; } = CrmCampaignChannel.Email;
    [BindProperty] public string Subject { get; set; } = "";
    [BindProperty] public string Message { get; set; } = "";
    [BindProperty] public string Objective { get; set; } = "";
    [BindProperty] public decimal? Budget { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "IRR";
    [BindProperty] public DateTime? ScheduledAt { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(string? notice = null, string? error = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Notice = notice switch
        {
            "created" => "کمپین به‌صورت پیش‌نویس ذخیره شد.",
            "scheduled" => "کمپین زمان‌بندی شد؛ هیچ پیامی ارسال نشده است.",
            "activated" => "کمپین فعال شد؛ وضعیت اجرا فقط برای پیگیری داخلی ثبت شد.",
            "completed" => "کمپین تکمیل شد.",
            "cancelled" => "کمپین لغو شد.",
            _ => null
        };
        Error = error switch
        {
            "invalid" => "اطلاعات کمپین معتبر نیست؛ فیلدها و تاریخ زمان‌بندی را بررسی کنید.",
            "notfound" => "گروه هدف در شرکت فعال پیدا نشد.",
            "transition" => "تغییر وضعیت انتخاب‌شده مجاز نیست.",
            _ => null
        };
        Groups = await db.CrmTargetGroups.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new GroupOption(x.Id, x.Name)).ToListAsync();
        Campaigns = await (from campaign in db.CrmCampaigns.AsNoTracking()
                           join targetGroup in db.CrmTargetGroups.AsNoTracking()
                               on new { campaign.CompanyId, campaign.TargetGroupId }
                               equals new { targetGroup.CompanyId, TargetGroupId = targetGroup.Id }
                           orderby campaign.UpdatedAtUtc descending
                           select new CampaignRow(campaign.Id, campaign.Name, targetGroup.Name, campaign.Channel,
                               campaign.Status, campaign.Budget, campaign.CurrencyCode,
                               campaign.ScheduledAtUtc, campaign.UpdatedAtUtc))
            .Take(250).ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Name = (Name ?? "").Trim();
        Subject = (Subject ?? "").Trim();
        Message = (Message ?? "").Trim();
        Objective = (Objective ?? "").Trim();
        CurrencyCode = (CurrencyCode ?? "").Trim().ToUpperInvariant();
        if (Name.Length is < 3 or > 140 || Subject.Length > 180 || Message.Length is < 3 or > 4000 ||
            Objective.Length > 500 || !Enum.IsDefined(Channel) ||
            (Budget.HasValue && (Budget.Value < 0 || Budget.Value > 9999999999999999.99m ||
                !Regex.IsMatch(CurrencyCode, "^[A-Z]{3}$"))) ||
            (ScheduledAt.HasValue && ScheduledAt.Value <= DateTime.Now))
            return RedirectToPage(new { error = "invalid" });
        var group = await db.CrmTargetGroups.SingleOrDefaultAsync(x => x.Id == TargetGroupId);
        if (group is null) return RedirectToPage(new { error = "notfound" });
        var now = DateTime.UtcNow;
        db.CrmCampaigns.Add(new CrmCampaign
        {
            TargetGroupId = group.Id, Name = Name, Channel = Channel,
            Subject = Subject, Message = Message, Objective = Objective,
            Budget = Budget, CurrencyCode = Budget.HasValue ? CurrencyCode : null,
            ScheduledAtUtc = ScheduledAt?.ToUniversalTime(),
            CreatedByUserId = UserId, Status = CrmCampaignStatus.Draft,
            CreatedAtUtc = now, UpdatedAtUtc = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.campaign.created",
            Description = "پیش‌نویس کمپین بازاریابی ایجاد شد.",
            EntityType = "CrmCampaign", EntityId = Name, OccurredAt = now
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { notice = "created" });
    }

    public async Task<IActionResult> OnPostChangeStatusAsync(int id, CrmCampaignStatus status)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!Enum.IsDefined(status)) return RedirectToPage(new { error = "invalid" });
        var campaign = await db.CrmCampaigns.SingleOrDefaultAsync(x => x.Id == id);
        if (campaign is null) return RedirectToPage(new { error = "notfound" });
        if (campaign.CreatedByUserId != UserId && !User.IsInRole("CompanyAdmin") && !User.IsInRole("SuperAdmin"))
            return Forbid();

        var allowed = campaign.Status switch
        {
            CrmCampaignStatus.Draft => status is CrmCampaignStatus.Scheduled or CrmCampaignStatus.Cancelled,
            CrmCampaignStatus.Scheduled => status is CrmCampaignStatus.Active or CrmCampaignStatus.Cancelled,
            CrmCampaignStatus.Active => status is CrmCampaignStatus.Completed or CrmCampaignStatus.Cancelled,
            _ => false
        };
        if (!allowed || (status == CrmCampaignStatus.Scheduled && campaign.ScheduledAtUtc is null))
            return RedirectToPage(new { error = "transition" });

        campaign.Status = status;
        campaign.UpdatedAtUtc = DateTime.UtcNow;
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.campaign.status-changed",
            Description = $"وضعیت کمپین «{campaign.Name}» به {status} تغییر کرد.",
            EntityType = "CrmCampaign", EntityId = id.ToString(), OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        var notice = status switch
        {
            CrmCampaignStatus.Scheduled => "scheduled",
            CrmCampaignStatus.Active => "activated",
            CrmCampaignStatus.Completed => "completed",
            _ => "cancelled"
        };
        return RedirectToPage(new { notice });
    }

    public static string ChannelLabel(CrmCampaignChannel channel) => channel switch
    {
        CrmCampaignChannel.Email => "ایمیل",
        CrmCampaignChannel.Sms => "پیامک",
        CrmCampaignChannel.Phone => "تماس تلفنی",
        CrmCampaignChannel.Event => "رویداد",
        _ => "سایر"
    };

    public static string StatusLabel(CrmCampaignStatus status) => status switch
    {
        CrmCampaignStatus.Draft => "پیش‌نویس",
        CrmCampaignStatus.Scheduled => "زمان‌بندی‌شده",
        CrmCampaignStatus.Active => "در حال اجرا",
        CrmCampaignStatus.Completed => "تکمیل‌شده",
        _ => "لغوشده"
    };
}
