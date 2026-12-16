using System.Security.Claims;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.KnowledgeBase;

[Authorize]
public sealed class ApprovalsModel(PortalDbContext db) : PageModel
{
    [BindProperty] public string Comments { get; set; } = "";
    public IReadOnlyList<ApprovalItem> Items { get; private set; } = [];
    public bool IsEnglish => CultureInfo.CurrentUICulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase);
    public string? Message { get; private set; }

    public sealed record ApprovalItem(KnowledgeArticle Article, KnowledgeApprovalRecord Pending, string CategoryName, string TemplateName);

    private async Task<(int CompanyId, string UserId, string Role)?> GetMemberAsync(CancellationToken ct)
    {
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(userId)) return null;
        var member = await db.CompanyMemberships.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct);
        return member is null ? null : (companyId.Value, userId, member.Role);
    }

    private static bool CanApprove(KnowledgeApprovalRecord pending, string userId, string role, bool isSuperAdmin) =>
        isSuperAdmin || role == "CompanyAdmin"
        || (!string.IsNullOrWhiteSpace(pending.ApproverUserId)
            ? pending.ApproverUserId == userId
            : pending.ApproverRole == role);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        Message = TempData["KnowledgeApprovalNotice"] as string;
        var member = await GetMemberAsync(ct);
        if (member is null) return Forbid();
        var isSuperAdmin = User.IsInRole("SuperAdmin");
        var articles = await db.KnowledgeArticles.AsNoTracking()
            .Include(x => x.CategoryNode).Include(x => x.Template)
            .Where(x => x.CompanyId == member.Value.CompanyId
                && (x.Status == KnowledgeArticleStates.Submitted || x.Status == KnowledgeArticleStates.InReview))
            .OrderBy(x => x.UpdatedAtUtc).Take(200).ToListAsync(ct);

        var items = new List<ApprovalItem>();
        foreach (var article in articles)
        {
            var pending = await db.KnowledgeApprovalRecords.AsNoTracking()
                .SingleOrDefaultAsync(x => x.CompanyId == member.Value.CompanyId && x.ArticleId == article.Id
                    && x.StepOrder == article.CurrentApprovalStep && x.Decision == "Pending", ct);
            if (pending is null || !CanApprove(pending, member.Value.UserId, member.Value.Role, isSuperAdmin)) continue;
            items.Add(new ApprovalItem(article, pending, article.CategoryNode?.Name ?? article.Category,
                article.Template is null ? "" : (IsEnglish ? article.Template.NameEn : article.Template.NameFa)));
        }
        Items = items;
        return Page();
    }

    public Task<IActionResult> OnPostApproveAsync(int articleId, CancellationToken ct) =>
        DecideAsync(articleId, "Approved", ct);

    public Task<IActionResult> OnPostReturnAsync(int articleId, CancellationToken ct) =>
        DecideAsync(articleId, "Returned", ct);

    public Task<IActionResult> OnPostRejectAsync(int articleId, CancellationToken ct) =>
        DecideAsync(articleId, "Rejected", ct);

    private async Task<IActionResult> DecideAsync(int articleId, string decision, CancellationToken ct)
    {
        var member = await GetMemberAsync(ct);
        if (member is null) return Forbid();
        var now = DateTime.UtcNow;
        var article = await db.KnowledgeArticles.SingleOrDefaultAsync(x =>
            x.CompanyId == member.Value.CompanyId && x.Id == articleId, ct);
        if (article is null) return NotFound();

        var pending = await db.KnowledgeApprovalRecords.SingleOrDefaultAsync(x =>
            x.CompanyId == member.Value.CompanyId && x.ArticleId == articleId
            && x.StepOrder == article.CurrentApprovalStep && x.Decision == "Pending", ct);
        if (pending is null || !CanApprove(pending, member.Value.UserId, member.Value.Role, User.IsInRole("SuperAdmin")))
            return Forbid();

        pending.Decision = decision;
        pending.Comments = (Comments ?? "").Trim();
        pending.ActorUserId = member.Value.UserId;
        pending.DecidedAtUtc = now;

        if (decision == "Approved")
        {
            var rules = await db.KnowledgeApprovalRules.AsNoTracking()
                .Where(x => x.CompanyId == member.Value.CompanyId && x.IsActive
                    && (x.CategoryId == article.CategoryId || x.CategoryId == null))
                .OrderBy(x => x.StepOrder).ToListAsync(ct);
            var next = rules.FirstOrDefault(x => x.StepOrder > pending.StepOrder);
            if (next is not null)
            {
                article.CurrentApprovalStep = next.StepOrder;
                article.Status = KnowledgeArticleStates.InReview;
                db.KnowledgeApprovalRecords.Add(new KnowledgeApprovalRecord
                {
                    CompanyId = member.Value.CompanyId, ArticleId = article.Id,
                    StepOrder = next.StepOrder, ApproverRole = next.ApproverRole,
                    ApproverUserId = next.ApproverUserId, Decision = "Pending", CreatedAtUtc = now
                });
            }
            else
            {
                article.Status = KnowledgeArticleStates.Published;
                article.IsPublished = true;
                article.PublishedAtUtc = now;
                article.ApprovedByUserId = member.Value.UserId;
                article.ApprovedAtUtc = now;
                var category = article.CategoryId is null ? null :
                    await db.KnowledgeCategories.SingleOrDefaultAsync(x => x.Id == article.CategoryId, ct);
                article.ReviewDueAtUtc = category is { ReviewCycleDays: > 0 } ? now.AddDays(category.ReviewCycleDays) : null;
                var version = await db.KnowledgeArticleVersions.SingleOrDefaultAsync(x =>
                    x.ArticleId == article.Id && x.VersionNumber == article.Version, ct);
                if (version is not null) version.Status = KnowledgeArticleStates.Published;
            }
        }
        else
        {
            article.Status = decision == "Returned" ? KnowledgeArticleStates.NeedsRevision : KnowledgeArticleStates.Rejected;
            article.IsPublished = false;
            article.PublishedAtUtc = null;
            article.CurrentApprovalStep = 0;
            var version = await db.KnowledgeArticleVersions.SingleOrDefaultAsync(x =>
                x.ArticleId == article.Id && x.VersionNumber == article.Version, ct);
            if (version is not null) version.Status = article.Status;
        }

        article.UpdatedByUserId = member.Value.UserId;
        article.UpdatedAtUtc = now;
        await db.SaveChangesAsync(ct);
        TempData["KnowledgeApprovalNotice"] = decision switch
        {
            "Approved" => IsEnglish ? "Approval recorded." : "تأیید ثبت شد.",
            "Returned" => IsEnglish ? "The article was returned for revision." : "مقاله برای اصلاح بازگردانده شد.",
            _ => IsEnglish ? "The article was rejected." : "مقاله رد شد."
        };
        return RedirectToPage();
    }
}