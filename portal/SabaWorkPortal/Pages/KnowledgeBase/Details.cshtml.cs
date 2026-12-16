using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.KnowledgeBase;

[Authorize]
public sealed class DetailsModel(PortalDbContext db) : PageModel
{
    public KnowledgeArticle? Article { get; private set; }
    public IReadOnlyList<KnowledgeArticleVersion> Versions { get; private set; } = [];
    public IReadOnlyList<KnowledgeApprovalRecord> ApprovalHistory { get; private set; } = [];
    public bool CanManage { get; private set; }
    public bool CanEdit { get; private set; }
    public bool CanReview { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(userId)) return Forbid();

        var membership = await db.CompanyMemberships.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct);
        if (membership is null) return Forbid();

        var role = membership.Role;
        CanManage = User.IsInRole("SuperAdmin") || role == "CompanyAdmin";
        Article = await db.KnowledgeArticles.AsNoTracking().Include(x => x.CategoryNode).Include(x => x.Template)
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (Article is null) return NotFound();

        var groupIds = await db.CompanyUserGroupMembers.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId).Select(x => x.GroupId).ToListAsync(ct);
        var canRead = Article.Status == KnowledgeArticleStates.Published && Article.IsPublished
            && (Article.EffectiveFromUtc == null || Article.EffectiveFromUtc <= DateTime.UtcNow)
            && (Article.EffectiveToUtc == null || Article.EffectiveToUtc >= DateTime.UtcNow)
            && CanReadArticle(Article, userId, role, groupIds, CanManage);

        var isOwner = Article.OwnerUserId == userId || Article.CreatedByUserId == userId;
        var pendingForUser = await db.KnowledgeApprovalRecords.AsNoTracking().AnyAsync(x =>
            x.ArticleId == id && x.Decision == "Pending"
            && (x.ApproverUserId == userId || x.ApproverRole == role), ct);
        CanReview = CanManage || pendingForUser;
        CanEdit = CanManage || (isOwner && Article.Status is KnowledgeArticleStates.Draft or KnowledgeArticleStates.NeedsRevision or KnowledgeArticleStates.Rejected);

        if (!canRead && !CanManage && !isOwner && !pendingForUser) return NotFound();

        Versions = await db.KnowledgeArticleVersions.AsNoTracking().Where(x => x.ArticleId == id)
            .OrderByDescending(x => x.VersionNumber).Take(30).ToListAsync(ct);
        ApprovalHistory = CanReview
            ? await db.KnowledgeApprovalRecords.AsNoTracking().Where(x => x.ArticleId == id).OrderBy(x => x.StepOrder).ToListAsync(ct)
            : [];
        return Page();
    }

    public string FormatDateTime(DateTime value)
    {
        var local = value.ToLocalTime();
        if (CultureInfo.CurrentUICulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return local.ToString("yyyy-MM-dd HH:mm");
        var pc = new PersianCalendar();
        return $"{pc.GetYear(local):0000}/{pc.GetMonth(local):00}/{pc.GetDayOfMonth(local):00} {local:HH:mm}";
    }

    private static bool CanReadArticle(KnowledgeArticle article, string userId, string role, IReadOnlyCollection<int> groups, bool canManage) =>
        canManage || (article.AccessLevel switch
        {
            KnowledgeAccessLevels.Company => true,
            KnowledgeAccessLevels.Roles => (article.AllowedRolesCsv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(role, StringComparer.Ordinal),
            KnowledgeAccessLevels.Groups => (article.AllowedGroupIdsCsv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => int.TryParse(x, out var id) ? id : -1).Any(groups.Contains),
            KnowledgeAccessLevels.Restricted => article.OwnerUserId == userId || article.CreatedByUserId == userId,
            _ => false
        });
}