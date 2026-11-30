using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Activity;

[Authorize]
public class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record ActivityRow(string ActionKey, string Description, string? EntityType, string? EntityId, DateTime OccurredAt, string ActorName);
    public IReadOnlyList<ActivityRow> Items { get; private set; } = [];
    public int TotalMatching { get; private set; }
    public int SecurityEvents { get; private set; }
    public int RequestEvents { get; private set; }
    public string PageTitle { get; private set; } = "تاریخچه فعالیت‌های من";
    public string PageDescription { get; private set; } = "فعالیت‌های ثبت‌شده حساب خود را جست‌وجو و دسته‌بندی کنید.";

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return;

        var membership = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive)
            .Select(m => m.Role)
            .FirstOrDefaultAsync();
        if (membership is null) return;

        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var isCompanyAdmin = isSuperAdmin || membership == "CompanyAdmin";
        var isTechnician = membership == "Technician";

        IQueryable<PortalActivityLog> baseQuery = db.ActivityLogs.AsNoTracking()
            .Where(x => x.CompanyId == companyId);

        if (isCompanyAdmin)
        {
            PageTitle = "گزارش فعالیت‌های شرکت";
            PageDescription = "سوابق ثبت‌شده کاربران و کارشناسان این شرکت؛ محدود به محدوده سازمانی فعال.";
        }
        else if (isTechnician)
        {
            PageTitle = "سوابق فعالیت‌های کارشناسی";
            PageDescription = "رویدادهای درخواست‌هایی که در حال حاضر به شما ارجاع شده‌اند.";
            var assignedCodes = db.ServiceRequests.AsNoTracking()
                .Where(t => t.CompanyId == companyId && t.AssignedTechnicianId == userId)
                .Select(t => t.TicketCode);
            baseQuery = baseQuery.Where(x => x.EntityType == "ServiceRequest"
                && x.EntityId != null && assignedCodes.Contains(x.EntityId));
        }
        else
        {
            baseQuery = baseQuery.Where(x => x.UserId == userId);
        }

        SecurityEvents = await baseQuery.CountAsync(x => x.ActionKey.Contains("security") || x.ActionKey.Contains("login"));
        RequestEvents = await baseQuery.CountAsync(x => x.EntityType == "ServiceRequest");
        var query = baseQuery;
        if (Category == "requests") query = query.Where(x => x.EntityType == "ServiceRequest");
        else if (Category == "security") query = query.Where(x => x.ActionKey.Contains("security") || x.ActionKey.Contains("login"));
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(x => x.Description.Contains(term)
                || (x.EntityId != null && x.EntityId.Contains(term))
                || x.ActionKey.Contains(term));
        }

        TotalMatching = await query.CountAsync();
        Items = await query.OrderByDescending(x => x.OccurredAt).Take(100)
            .Select(x => new ActivityRow(
                x.ActionKey,
                x.Description,
                x.EntityType,
                x.EntityId,
                x.OccurredAt,
                db.Users.Where(u => u.Id == x.UserId).Select(u => u.DisplayName).FirstOrDefault() ?? "کاربر نامشخص"))
            .ToListAsync();
    }
}