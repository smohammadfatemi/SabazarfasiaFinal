using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.KnowledgeBase;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<KnowledgeArticle> Articles { get; private set; } = [];
    public IReadOnlyList<string> Categories { get; private set; } = [];
    public IReadOnlyList<KnowledgeArticle> DraftArticles { get; private set; } = [];
    public bool CanManage { get; private set; }
    public bool CanReview { get; private set; }
    public bool CanContribute { get; private set; }
    public bool IsEnglish => System.Globalization.CultureInfo.CurrentUICulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase);
    public string FormatDate(DateTime value)
    {
        var local = value.ToLocalTime();
        if (IsEnglish) return local.ToString("yyyy-MM-dd");
        var pc = new System.Globalization.PersianCalendar();
        return $"{pc.GetYear(local):0000}/{pc.GetMonth(local):00}/{pc.GetDayOfMonth(local):00}";
    }

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(userId)) return;

        var membership = await db.CompanyMemberships.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct);
        if (membership is null) return;

        var role = membership.Role;
        CanManage = User.IsInRole("SuperAdmin") || role == "CompanyAdmin";
        CanReview = CanManage || role is "KnowledgeReviewer" or "KnowledgeApprover";
        CanContribute = true;

        var groupIds = await db.CompanyUserGroupMembers.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId)
            .Select(x => x.GroupId).ToListAsync(ct);
        var now = DateTime.UtcNow;

        var published = await db.KnowledgeArticles.AsNoTracking()
            .Include(x => x.CategoryNode)
            .Where(x => x.CompanyId == companyId
                && x.IsPublished
                && x.Status == KnowledgeArticleStates.Published
                && (x.EffectiveFromUtc == null || x.EffectiveFromUtc <= now)
                && (x.EffectiveToUtc == null || x.EffectiveToUtc >= now))
            .OrderByDescending(x => x.IsPinned)
            .ThenByDescending(x => x.UpdatedAtUtc)
            .Take(500)
            .ToListAsync(ct);

        var visible = published.Where(x => CanRead(x, userId, role, groupIds, CanManage)).ToList();
        if (!string.IsNullOrWhiteSpace(Category))
            visible = visible.Where(x => string.Equals(x.CategoryNode?.Name ?? x.Category, Category.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            visible = visible.Where(x => x.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Summary.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Content.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Tags.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Category.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        Articles = visible;
        Categories = published.Where(x => CanRead(x, userId, role, groupIds, CanManage))
            .Select(x => x.CategoryNode?.Name ?? x.Category).Distinct().OrderBy(x => x).ToList();

        DraftArticles = await db.KnowledgeArticles.AsNoTracking()
            .Where(x => x.CompanyId == companyId
                && x.Status != KnowledgeArticleStates.Published
                && (CanManage || x.OwnerUserId == userId || x.CreatedByUserId == userId))
            .OrderByDescending(x => x.UpdatedAtUtc).Take(100).ToListAsync(ct);
    }

    private static bool CanRead(KnowledgeArticle article, string userId, string role, IReadOnlyCollection<int> groupIds, bool canManage)
    {
        if (canManage) return true;
        return article.AccessLevel switch
        {
            KnowledgeAccessLevels.Company => true,
            KnowledgeAccessLevels.Roles => Split(article.AllowedRolesCsv).Contains(role, StringComparer.Ordinal),
            KnowledgeAccessLevels.Groups => SplitInts(article.AllowedGroupIdsCsv).Any(groupIds.Contains),
            KnowledgeAccessLevels.Restricted => article.OwnerUserId == userId || article.CreatedByUserId == userId,
            _ => false
        };
    }

    private static IEnumerable<string> Split(string? csv) =>
        (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static IEnumerable<int> SplitInts(string? csv) =>
        Split(csv).Select(x => int.TryParse(x, out var value) ? value : -1).Where(x => x > 0);
}