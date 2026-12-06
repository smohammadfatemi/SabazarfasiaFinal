using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Technician;

[Authorize]
public sealed class SlaModel(PortalDbContext db) : PageModel
{
    private const int MaximumTargetMinutes = 525600;

    public sealed record PolicyRow(
        TicketPriority Priority,
        int FirstResponseTargetMinutes,
        int ResolutionTargetMinutes,
        bool IsEnabled,
        bool IsConfigured);

    public IReadOnlyList<PolicyRow> Policies { get; private set; } = [];
    public sealed record HistoryRow(string UserName, string Priority, string Description, DateTime OccurredAtUtc);
    public IReadOnlyList<HistoryRow> History { get; private set; } = [];
    public string? Feedback { get; private set; }
    public string? Error { get; private set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> CanManageAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is null) return false;

        return User.IsInRole("SuperAdmin")
            || await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking().AnyAsync(m =>
                m.UserId == UserId && m.CompanyId == db.CurrentCompanyId
                && m.IsActive && m.Role == "CompanyAdmin");
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanManageAsync()) return Forbid();

        await LoadAsync();
        Feedback = TempData["SlaFeedback"] as string;
        Error = TempData["SlaError"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(
        int priority,
        int firstResponseTargetMinutes,
        int resolutionTargetMinutes,
        bool isEnabled)
    {
        if (!await CanManageAsync()) return Forbid();
        if (!Enum.IsDefined(typeof(TicketPriority), priority))
            return BadRequest("اولویت انتخاب‌شده معتبر نیست.");

        if (firstResponseTargetMinutes is < 1 or > MaximumTargetMinutes
            || resolutionTargetMinutes is < 1 or > MaximumTargetMinutes
            || resolutionTargetMinutes < firstResponseTargetMinutes)
        {
            TempData["SlaError"] = "مهلت‌ها باید حداقل یک دقیقه باشند و مهلت حل نباید کمتر از مهلت پاسخ اولیه باشد.";
            return RedirectToPage();
        }

        var selectedPriority = (TicketPriority)priority;
        var policy = await db.ServiceRequestSlaPolicies
            .FirstOrDefaultAsync(x => x.Priority == selectedPriority);
        var wasConfigured = policy is not null;
        var previousFirstResponse = policy?.FirstResponseTargetMinutes ?? 0;
        var previousResolution = policy?.ResolutionTargetMinutes ?? 0;
        var previousEnabled = policy?.IsEnabled ?? false;

        if (policy is null)
        {
            policy = new ServiceRequestSlaPolicy { Priority = selectedPriority };
            db.ServiceRequestSlaPolicies.Add(policy);
        }

        policy.FirstResponseTargetMinutes = firstResponseTargetMinutes;
        policy.ResolutionTargetMinutes = resolutionTargetMinutes;
        policy.IsEnabled = isEnabled;
        policy.UpdatedByUserId = UserId;
        policy.UpdatedAtUtc = DateTime.UtcNow;

        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "ticket.sla-policy.updated",
            EntityType = "ServiceRequestSlaPolicy",
            EntityId = selectedPriority.ToString(),
            Description = wasConfigured
                ? $"سیاست SLA اولویت «{selectedPriority}» از پاسخ {previousFirstResponse} و حل {previousResolution} دقیقه ({(previousEnabled ? "فعال" : "غیرفعال")}) به پاسخ {firstResponseTargetMinutes} و حل {resolutionTargetMinutes} دقیقه ({(isEnabled ? "فعال" : "غیرفعال")}) تغییر یافت."
                : $"سیاست SLA اولویت «{selectedPriority}» با مهلت پاسخ {firstResponseTargetMinutes} و حل {resolutionTargetMinutes} دقیقه ایجاد شد؛ وضعیت: {(isEnabled ? "فعال" : "غیرفعال")}.",
            OccurredAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        TempData["SlaFeedback"] = "تنظیمات SLA با موفقیت ذخیره شد.";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        var existing = await db.ServiceRequestSlaPolicies.AsNoTracking().ToListAsync();
        Policies = Enum.GetValues<TicketPriority>()
            .Select(priority =>
            {
                var policy = existing.FirstOrDefault(x => x.Priority == priority);
                return policy is null
                    ? new PolicyRow(priority, 0, 0, false, false)
                    : new PolicyRow(
                        priority,
                        policy.FirstResponseTargetMinutes,
                        policy.ResolutionTargetMinutes,
                        policy.IsEnabled,
                        true);
            })
            .ToList();

        History = await (
            from activity in db.ActivityLogs.AsNoTracking()
            join user in db.Users.AsNoTracking() on activity.UserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            where activity.ActionKey == "ticket.sla-policy.updated"
            orderby activity.OccurredAt descending
            select new HistoryRow(
                user == null || string.IsNullOrWhiteSpace(user.DisplayName) ? "کاربر" : user.DisplayName,
                activity.EntityId ?? "",
                activity.Description,
                activity.OccurredAt))
            .Take(50)
            .ToListAsync();
    }
}