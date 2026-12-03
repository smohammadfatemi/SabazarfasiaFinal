using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class TargetGroupsModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<GroupRow> Groups { get; private set; } = [];
    public sealed record GroupRow(int Id, string Name, string Description, int MatchingCustomers, DateTime UpdatedAtUtc);
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public string Status { get; set; } = "";
    [BindProperty] public bool DueOnly { get; set; }
    [BindProperty] public bool StaleOnly { get; set; }
    [BindProperty] public bool UpcomingOnly { get; set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private sealed record Criteria(int Version, string Status, bool DueOnly, bool StaleOnly, bool UpcomingOnly);

    public async Task<IActionResult> OnGetAsync(int? editId = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var now = DateTime.UtcNow;
        var groups = await db.CrmTargetGroups.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var rows = new List<GroupRow>();
        foreach (var group in groups)
        {
            Criteria? criteria;
            try { criteria = JsonSerializer.Deserialize<Criteria>(group.CriteriaJson); }
            catch (JsonException) { continue; }
            if (criteria is null || criteria.Version != 1) continue;
            var q = db.CrmCustomers.AsNoTracking();
            if (Enum.TryParse<CrmCustomerStatus>(criteria.Status, true, out var status) && Enum.IsDefined(status))
                q = q.Where(c => c.Status == status);
            if (criteria.DueOnly) q = q.Where(c => c.NextFollowUpAt != null && c.NextFollowUpAt <= now);
            if (criteria.UpcomingOnly) q = q.Where(c => c.NextFollowUpAt > now && c.NextFollowUpAt <= now.AddDays(7));
            if (criteria.StaleOnly) q = q.Where(c => !db.CrmActivities.Any(a => a.CustomerId == c.Id && a.OccurredAt >= now.AddDays(-30) && a.OccurredAt <= now));
            rows.Add(new GroupRow(group.Id, group.Name, group.Description, await q.CountAsync(), group.UpdatedAtUtc));
        }
        Groups = rows;
        if (editId is > 0)
        {
            var selected = await db.CrmTargetGroups.AsNoTracking().SingleOrDefaultAsync(x => x.Id == editId.Value);
            if (selected is not null)
            {
                try
                {
                    var criteria = JsonSerializer.Deserialize<Criteria>(selected.CriteriaJson);
                    if (criteria is { Version: 1 })
                    {
                        EditId = selected.Id;
                        Name = selected.Name;
                        Description = selected.Description;
                        Status = criteria.Status;
                        DueOnly = criteria.DueOnly;
                        StaleOnly = criteria.StaleOnly;
                        UpcomingOnly = criteria.UpcomingOnly;
                    }
                }
                catch (JsonException) { }
            }
        }
        Notice = TempData["Notice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Name = (Name ?? "").Trim(); Description = (Description ?? "").Trim(); Status = (Status ?? "").Trim();
        if (Name.Length is < 2 or > 100 || Description.Length > 500 ||
            (Status.Length > 0 && (!Enum.TryParse<CrmCustomerStatus>(Status, true, out var parsed) || !Enum.IsDefined(parsed))) ||
            (DueOnly && UpcomingOnly) || (StaleOnly && (DueOnly || UpcomingOnly)))
        { Error = "نام یا معیارهای گروه معتبر نیستند؛ ترکیب فیلترهای زمانی را بررسی کنید."; await OnGetAsync(); return Page(); }
        var criteria = new Criteria(1, Status, DueOnly, StaleOnly, UpcomingOnly);
        var json = JsonSerializer.Serialize(criteria);
        if (json.Length > 2000) { Error = "معیارهای گروه بیش از حد طولانی هستند."; await OnGetAsync(); return Page(); }
        var now = DateTime.UtcNow;
        try
        {
            if (EditId is > 0)
            {
                var existing = await db.CrmTargetGroups.SingleOrDefaultAsync(x => x.Id == EditId.Value);
                if (existing is null) return NotFound();
                existing.Name = Name;
                existing.Description = Description;
                existing.CriteriaJson = json;
                existing.UpdatedAtUtc = now;
            }
            else
            {
                db.CrmTargetGroups.Add(new CrmTargetGroup { Name = Name, Description = Description, CriteriaJson = json, CreatedByUserId = UserId, CreatedAtUtc = now, UpdatedAtUtc = now });
            }
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException) { Error = "گروهی با این نام از قبل در شرکت ثبت شده است."; await OnGetAsync(EditId); return Page(); }
        TempData["Notice"] = EditId is > 0
            ? "گروه هدف ویرایش شد؛ اعضا همچنان به‌صورت پویا محاسبه می‌شوند."
            : "گروه هدف ذخیره شد؛ اعضا به‌صورت پویا از بانک مشتریان محاسبه می‌شوند.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var group = await db.CrmTargetGroups.SingleOrDefaultAsync(x => x.Id == id);
        if (group is null) return NotFound();
        db.CrmTargetGroups.Remove(group);
        await db.SaveChangesAsync();
        TempData["Notice"] = "گروه هدف حذف شد.";
        return RedirectToPage();
    }
}
