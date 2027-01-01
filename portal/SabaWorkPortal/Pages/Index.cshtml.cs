using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages;

public sealed class IndexModel(PortalDbContext db, MenuPermissionService menuPermissions) : PageModel
{
    public bool IsAuthenticated { get; private set; }
    public bool HasCompany { get; private set; }
    public bool CanCreateReminder { get; private set; }
    public bool CanSeeTeamQueue { get; private set; }
    public bool CanSeePersonnel { get; private set; }
    public string DisplayName { get; private set; } = "همکار گرامی";
    public string CompanyName { get; private set; } = "";
    public int? ActiveCompanyId { get; private set; }
    public string? CompanyLogoUrl { get; private set; }
    public string? PromotionImageUrl { get; private set; }
    public string? PromotionLogoUrl { get; private set; }
    public string? PromotionProductUrl { get; private set; }
    public CompanyDocumentProfile Promotion { get; private set; } = new();
    public HashSet<string> VisibleMenuKeys { get; private set; } = new(StringComparer.Ordinal);
    public int OpenRequests { get; private set; }
    public int UrgentRequests { get; private set; }
    public int MyOpenRequests { get; private set; }
    public int ActiveProjects { get; private set; }
    public int MyPendingTasks { get; private set; }
    public int UnreadNotifications { get; private set; }
    public int UnreadMessages { get; private set; }
    public int ProductionOpenOrders { get; private set; }
    public int ProductionInProgressOrders { get; private set; }
    public int ProductionQualityHoldOrders { get; private set; }
    public int ProductionApprovedBoms { get; private set; }
    public string ProductionGoodQuantitySummary { get; private set; } = "—";
    public string ProductionScrapQuantitySummary { get; private set; } = "—";
    public string ProductionYieldSummary { get; private set; } = "—";
    public IReadOnlyList<RequestItem> RecentRequests { get; private set; } = [];
    public IReadOnlyList<ProjectItem> Projects { get; private set; } = [];
    public IReadOnlyList<TaskItem> DueTasks { get; private set; } = [];

    public sealed record RequestItem(string Code, string Subject, TicketPriority Priority, TicketStatus Status, DateTime CreatedAt);
    public sealed record ProjectItem(int Id, string Name, int Progress, string Status);
    public sealed record TaskItem(string Title, string ProjectName, DateTime? DueAt, string Status, TicketPriority Priority);

    public async Task OnGetAsync()
    {
        IsAuthenticated = User.Identity?.IsAuthenticated == true;
        if (!IsAuthenticated) return;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return;
        DisplayName = await db.Users.AsNoTracking().Where(u => u.Id == userId)
            .Select(u => u.DisplayName).FirstOrDefaultAsync() ?? User.Identity?.Name ?? "همکار گرامی";

        var companyId = db.CurrentCompanyId;
        if (companyId is null) return;
        ActiveCompanyId = companyId;
        HasCompany = true;
        CompanyName = await db.Companies.AsNoTracking().Where(c => c.Id == companyId.Value)
            .Select(c => c.Name).FirstOrDefaultAsync() ?? "شرکت فعال";
        VisibleMenuKeys = await menuPermissions.GetAllowedMenuKeysAsync(User);
        Promotion = await CompanyDocumentProfileStore.LoadAsync(companyId.Value);

        var logoDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SabaWorkPortal", "Branding", companyId.Value.ToString());
        if (Directory.Exists(logoDirectory) && Directory.EnumerateFiles(logoDirectory, "logo.*").Any())
            CompanyLogoUrl = "/Admin/Branding?handler=Logo";
        if (Directory.Exists(logoDirectory) && Directory.EnumerateFiles(logoDirectory, "promotion.*").Any())
            PromotionImageUrl = "/Admin/Branding?handler=PromotionImage";
        if (Directory.Exists(logoDirectory) && Directory.EnumerateFiles(logoDirectory, "promotion-logo.*").Any())
            PromotionLogoUrl = "/Admin/Branding?handler=PromotionLogo";
        if (Directory.Exists(logoDirectory) && Directory.EnumerateFiles(logoDirectory, "promotion-product.*").Any())
            PromotionProductUrl = "/Admin/Branding?handler=PromotionProduct";

        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId.Value && m.UserId == userId && m.IsActive)
            .Select(m => m.Role).FirstOrDefaultAsync();
        CanCreateReminder = User.IsInRole("SuperAdmin") || role is not null;
        CanSeePersonnel = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "HRManager";
        CanSeeTeamQueue = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";

        var canSeeRequests = VisibleMenuKeys.Contains("Requests") || VisibleMenuKeys.Contains("Technician");
        if (canSeeRequests)
        {
            var requests = db.ServiceRequests.AsNoTracking();
            var visibleRequests = CanSeeTeamQueue ? requests : requests.Where(x => x.RequesterId == userId);
            var requestSummary = await visibleRequests
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    Open = group.Count(x => x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته),
                    Urgent = group.Count(x => x.Priority == TicketPriority.فوری
                && x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته),
                    MyOpen = group.Count(x => x.RequesterId == userId
                && x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته)
                })
                .SingleOrDefaultAsync();
            OpenRequests = requestSummary?.Open ?? 0;
            UrgentRequests = requestSummary?.Urgent ?? 0;
            MyOpenRequests = requestSummary?.MyOpen ?? 0;
            RecentRequests = await visibleRequests.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                .Take(6).Select(x => new RequestItem(x.TicketCode, x.Subject, x.Priority, x.Status, x.CreatedAt)).ToListAsync();
        }

        if (VisibleMenuKeys.Contains("Projects"))
        {
            ActiveProjects = await db.Projects.AsNoTracking().CountAsync(p => p.Status != "تکمیل‌شده" && p.Status != "لغو‌شده");
            MyPendingTasks = await db.ProjectTasks.AsNoTracking().CountAsync(t => t.AssigneeId == userId
                && t.Status != "انجام‌شده" && t.Status != "تکمیل‌شده");
            Projects = await db.Projects.AsNoTracking().OrderByDescending(p => p.ProgressPercent)
                .ThenBy(p => p.Name).Take(5)
                .Select(p => new ProjectItem(p.Id, p.Name, p.ProgressPercent, p.Status)).ToListAsync();
            DueTasks = await db.ProjectTasks.AsNoTracking()
                .Where(t => t.AssigneeId == userId && t.Status != "انجام‌شده" && t.Status != "تکمیل‌شده")
                .OrderBy(t => t.DueAt == null).ThenBy(t => t.DueAt).Take(5)
                .Select(t => new TaskItem(t.Title, t.Project!.Name, t.DueAt, t.Status, t.Priority)).ToListAsync();
        }

        if (VisibleMenuKeys.Contains("Notifications"))
            UnreadNotifications = await db.Notifications.AsNoTracking().CountAsync(n => n.UserId == userId && n.ReadAt == null);
        if (VisibleMenuKeys.Contains("Messages"))
            UnreadMessages = await db.DirectMessages.AsNoTracking().CountAsync(m => m.RecipientId == userId && m.ReadAt == null);

        if (VisibleMenuKeys.Contains("Manufacturing"))
        {
            var productionOrders = db.ProductionOrders.AsNoTracking()
                .Where(x => x.CompanyId == companyId.Value);
            var productionSummary = await productionOrders
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    Open = group.Count(x =>
                x.Status == ProductionOrderStatus.Planned
                || x.Status == ProductionOrderStatus.Released
                || x.Status == ProductionOrderStatus.InProgress),
                    InProgress = group.Count(x => x.Status == ProductionOrderStatus.InProgress),
                    QualityHold = group.Count(x => x.Status == ProductionOrderStatus.QualityHold)
                })
                .SingleOrDefaultAsync();
            ProductionOpenOrders = productionSummary?.Open ?? 0;
            ProductionInProgressOrders = productionSummary?.InProgress ?? 0;
            ProductionQualityHoldOrders = productionSummary?.QualityHold ?? 0;
            var productionUnitSummary = await productionOrders
                .Where(x => x.Status != ProductionOrderStatus.Cancelled)
                .Join(db.InventoryItems.AsNoTracking(),
                    order => new { order.CompanyId, Id = order.ProductItemId },
                    item => new { item.CompanyId, Id = item.Id },
                    (order, item) => new { item.Unit, order.GoodQuantity, order.ScrapQuantity })
                .GroupBy(x => x.Unit)
                .Select(group => new
                {
                    Unit = group.Key,
                    Good = group.Sum(x => x.GoodQuantity),
                    Scrap = group.Sum(x => x.ScrapQuantity)
                })
                .OrderBy(x => x.Unit)
                .ToListAsync();
            ProductionGoodQuantitySummary = productionUnitSummary.Count == 0
                ? "—"
                : string.Join(" · ", productionUnitSummary.Select(x => $"{x.Good:N2} {x.Unit}"));
            ProductionScrapQuantitySummary = productionUnitSummary.Count == 0
                ? "—"
                : string.Join(" · ", productionUnitSummary.Select(x => $"{x.Scrap:N2} {x.Unit}"));
            var yieldByUnit = productionUnitSummary
                .Where(x => x.Good + x.Scrap > 0m)
                .Select(x => $"{x.Unit}: {Math.Round(x.Good * 100m / (x.Good + x.Scrap), 1):N1}%")
                .ToList();
            ProductionYieldSummary = yieldByUnit.Count == 0 ? "—" : string.Join(" · ", yieldByUnit);
            ProductionApprovedBoms = await db.ManufacturingBoms.AsNoTracking()
                .CountAsync(x => x.CompanyId == companyId.Value
                    && x.Status == ManufacturingBomStatus.Approved);
        }
    }
}
