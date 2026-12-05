using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Reports;

[Authorize]
public sealed class OverviewModel(PortalDbContext db) : PageModel
{
    public sealed record RequestStatusRow(string Status, int Count);
    public sealed record PriorityRow(string Priority, int Count);
    public IReadOnlyList<RequestStatusRow> RequestStatuses { get; private set; } = [];
    public IReadOnlyList<PriorityRow> RequestPriorities { get; private set; } = [];
    public int TotalRequests { get; private set; }
    public int OpenRequests { get; private set; }
    public int CriticalRequests { get; private set; }
    public int UnassignedRequests { get; private set; }
    public int ActiveProjects { get; private set; }
    public int OverdueTasks { get; private set; }
    public int OpenTasks { get; private set; }
    public int OverdueFollowUps { get; private set; }
    public int FollowUpsToday { get; private set; }
    public int OpenOpportunities { get; private set; }
    public decimal WeightedPipeline { get; private set; }
    public string CurrencyCode { get; private set; } = "واحد پول ثبت‌شده در فرصت‌ها";

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return Forbid();

        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
        if (role is null || (!User.IsInRole("SuperAdmin") && role != "CompanyAdmin"))
            return Forbid();

        var now = DateTime.UtcNow;
        var requests = db.ServiceRequests.AsNoTracking();
        TotalRequests = await requests.CountAsync();
        OpenRequests = await requests.CountAsync(x => x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته);
        CriticalRequests = await requests.CountAsync(x => x.Priority == TicketPriority.فوری && x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته);
        UnassignedRequests = await requests.CountAsync(x => x.AssignedTechnicianId == null || x.AssignedTechnicianId == "");
        RequestStatuses = await requests.GroupBy(x => x.Status)
            .Select(g => new RequestStatusRow(g.Key.ToString(), g.Count()))
            .OrderByDescending(x => x.Count).ToListAsync();
        RequestPriorities = await requests.GroupBy(x => x.Priority)
            .Select(g => new PriorityRow(g.Key.ToString(), g.Count()))
            .OrderByDescending(x => x.Count).ToListAsync();

        var tasks = db.ProjectTasks.AsNoTracking();
        OpenTasks = await tasks.CountAsync(x => x.Status != "تکمیل‌شده");
        OverdueTasks = await tasks.CountAsync(x => x.Status != "تکمیل‌شده" && x.DueAt != null && x.DueAt < now);
        ActiveProjects = await db.Projects.CountAsync(x => x.Status != "تکمیل‌شده");

        var customers = db.CrmCustomers.AsNoTracking();
        OverdueFollowUps = await customers.CountAsync(x => x.NextFollowUpAt != null && x.NextFollowUpAt <= now && x.Status != CrmCustomerStatus.Inactive);
        FollowUpsToday = await customers.CountAsync(x => x.NextFollowUpAt >= now.Date && x.NextFollowUpAt < now.Date.AddDays(1) && x.Status != CrmCustomerStatus.Inactive);

        var opportunities = db.CrmOpportunities.AsNoTracking()
            .Where(x => x.Stage != CrmOpportunityStage.Won && x.Stage != CrmOpportunityStage.Lost);
        OpenOpportunities = await opportunities.CountAsync();
        // Do not add values from different currencies. The pipeline total is shown only
        // when every open opportunity has the same currency code.
        var currencies = await opportunities.Where(x => x.Amount != null)
            .Select(x => x.CurrencyCode).Distinct().Take(2).ToListAsync();
        if (currencies.Count == 1 && !string.IsNullOrWhiteSpace(currencies[0]))
        {
            CurrencyCode = currencies[0]!;
            WeightedPipeline = await opportunities.Where(x => x.Amount != null)
                .SumAsync(x => x.Amount!.Value * x.ProbabilityPercent / 100m);
        }
        else if (currencies.Count == 0)
        {
            WeightedPipeline = 0;
            CurrencyCode = "مبلغ ثبت نشده";
        }
        else
        {
            CurrencyCode = "چندارزی؛ جمع نمایش داده نمی‌شود";
            WeightedPipeline = 0;
        }

        return Page();
    }
}
