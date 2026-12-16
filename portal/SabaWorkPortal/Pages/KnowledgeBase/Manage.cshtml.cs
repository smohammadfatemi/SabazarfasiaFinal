using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.KnowledgeBase;

[Authorize]
public sealed class ManageModel(PortalDbContext db) : PageModel
{
    [BindProperty] public ArticleInput Input { get; set; } = new();
    public int? ArticleId { get; private set; }
    public bool CanManage { get; private set; }
    public bool IsEnglish => CultureInfo.CurrentUICulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase);
    public IReadOnlyList<CategoryOption> Categories { get; private set; } = [];
    public IReadOnlyList<TemplateOption> Templates { get; private set; } = [];
    public IReadOnlyList<GroupOption> Groups { get; private set; } = [];
    public IReadOnlyList<string> RoleOptions { get; } =
    [
        "Employee", "Technician", "WarehouseStaff", "WarehouseManager", "HRManager",
        "ProductionManager", "ProductionPlanner", "ProductionOperator", "QualityManager",
        "FinanceManager", "CostAccountant", "KnowledgeReviewer", "KnowledgeApprover", "CompanyAdmin"
    ];

    public sealed class ArticleInput
    {
        [Required, StringLength(200)] public string Title { get; set; } = "";
        [Required] public int? CategoryId { get; set; }
        [Required] public int? TemplateId { get; set; }
        [Required, StringLength(1000)] public string Summary { get; set; } = "";
        [Required] public string Content { get; set; } = "";
        [StringLength(500)] public string Tags { get; set; } = "";
        [Required] public string AccessLevel { get; set; } = KnowledgeAccessLevels.Company;
        public List<string> AllowedRoles { get; set; } = [];
        public List<int> AllowedGroupIds { get; set; } = [];
        [StringLength(1000)] public string ChangeSummary { get; set; } = "";
        public bool IsPinned { get; set; }
        public bool SubmitForApproval { get; set; }
    }

    public sealed record CategoryOption(int Id, string Path, int? RequiredTemplateId, string DefaultAccessLevel, bool RequiresApproval);
    public sealed record TemplateOption(int Id, string Code, string NameFa, string NameEn, string DescriptionFa, string DescriptionEn, IReadOnlyList<string> Headings);
    public sealed record GroupOption(int Id, string Name);

    private async Task<(int CompanyId, string UserId, string Role)?> GetMemberAsync(CancellationToken ct)
    {
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(userId)) return null;
        var member = await db.CompanyMemberships.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct);
        return member is null ? null : (companyId.Value, userId, member.Role);
    }

    private async Task LoadOptionsAsync(int companyId, CancellationToken ct)
    {
        var categories = await db.KnowledgeCategories.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToListAsync(ct);
        var categoryMap = categories.ToDictionary(x => x.Id);
        Categories = categories.Select(x => new CategoryOption(x.Id, BuildCategoryPath(x, categoryMap),
            x.RequiredTemplateId, x.DefaultAccessLevel, x.RequiresApproval)).ToList();

        var templates = await db.KnowledgeTemplates.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Code).ThenBy(x => x.Version).ToListAsync(ct);
        Templates = templates.Select(x => new TemplateOption(
            x.Id, x.Code, x.NameFa, x.NameEn, x.DescriptionFa, x.DescriptionEn,
            ParseHeadings(IsEnglish ? x.RequiredHeadingsEnJson : x.RequiredHeadingsFaJson))).ToList();

        Groups = await db.CompanyUserGroups.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Name).Select(x => new GroupOption(x.Id, x.Name)).ToListAsync(ct);
    }

    private static string BuildCategoryPath(KnowledgeCategory category, IReadOnlyDictionary<int, KnowledgeCategory> map)
    {
        var parts = new Stack<string>();
        var current = category;
        var guard = new HashSet<int>();
        while (true)
        {
            if (!guard.Add(current.Id)) break;
            parts.Push(current.Name);
            if (current.ParentCategoryId is null || !map.TryGetValue(current.ParentCategoryId.Value, out var parent)) break;
            current = parent;
        }
        return string.Join(" / ", parts);
    }

    private static IReadOnlyList<string> ParseHeadings(string json)
    {
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
        catch (JsonException) { return []; }
    }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken ct)
    {
        var member = await GetMemberAsync(ct);
        if (member is null) return Forbid();
        CanManage = User.IsInRole("SuperAdmin") || member.Value.Role == "CompanyAdmin";
        await LoadOptionsAsync(member.Value.CompanyId, ct);

        if (id is null) return Page();
        var article = await db.KnowledgeArticles.Include(x => x.CategoryNode).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (article is null) return NotFound();
        var isOwner = article.OwnerUserId == member.Value.UserId || article.CreatedByUserId == member.Value.UserId;
        if (!CanManage && !isOwner) return Forbid();
        if (article.Status is KnowledgeArticleStates.Submitted or KnowledgeArticleStates.InReview) return Forbid();
        if (!CanManage && article.Status is not (KnowledgeArticleStates.Draft or KnowledgeArticleStates.NeedsRevision or KnowledgeArticleStates.Rejected))
            return Forbid();

        ArticleId = article.Id;
        Input = new ArticleInput
        {
            Title = article.Title,
            CategoryId = article.CategoryId,
            TemplateId = article.TemplateId,
            Summary = article.Summary,
            Content = article.Content,
            Tags = article.Tags,
            AccessLevel = article.AccessLevel,
            AllowedRoles = SplitCsv(article.AllowedRolesCsv),
            AllowedGroupIds = SplitCsv(article.AllowedGroupIdsCsv).Select(x => int.TryParse(x, out var value) ? value : -1).Where(x => x > 0).ToList(),
            IsPinned = article.IsPinned,
            SubmitForApproval = false
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id, CancellationToken ct)
    {
        var member = await GetMemberAsync(ct);
        if (member is null) return Forbid();
        var companyId = member.Value.CompanyId;
        var userId = member.Value.UserId;
        CanManage = User.IsInRole("SuperAdmin") || member.Value.Role == "CompanyAdmin";

        KnowledgeArticle? article = null;
        if (id is not null)
        {
            article = await db.KnowledgeArticles.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (article is null) return NotFound();
            var isOwner = article.OwnerUserId == userId || article.CreatedByUserId == userId;
            if (!CanManage && !isOwner) return Forbid();
            if (!CanManage && article.Status is not (KnowledgeArticleStates.Draft or KnowledgeArticleStates.NeedsRevision or KnowledgeArticleStates.Rejected))
                return Forbid();
            if (article.Status is KnowledgeArticleStates.Submitted or KnowledgeArticleStates.InReview)
                return Forbid();
        }

        await LoadOptionsAsync(companyId, ct);
        if (!ModelState.IsValid) { ArticleId = id; return Page(); }

        var category = await db.KnowledgeCategories.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == Input.CategoryId && x.IsActive, ct);
        if (category is null)
        {
            ModelState.AddModelError(nameof(Input.CategoryId), IsEnglish ? "Select an active category." : "یک دسته‌بندی فعال انتخاب کنید.");
            ArticleId = id; return Page();
        }
        if (!CanManage && !string.IsNullOrWhiteSpace(category.OwnerRole)
            && !string.Equals(category.OwnerRole, member.Value.Role, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(Input.CategoryId), IsEnglish
                ? "Only the category's responsible role may submit knowledge here."
                : "فقط نقش مسئول تعیین‌شده برای این دسته مجاز به ثبت دانش در این بخش است.");
            ArticleId = id; return Page();
        }

        var template = await db.KnowledgeTemplates.SingleOrDefaultAsync(x => x.Id == Input.TemplateId && x.IsActive, ct);
        if (template is null || (category.RequiredTemplateId is not null && category.RequiredTemplateId != template.Id))
        {
            ModelState.AddModelError(nameof(Input.TemplateId), IsEnglish ? "The selected template is not allowed for this category." : "قالب انتخاب‌شده برای این دسته‌بندی مجاز نیست.");
            ArticleId = id; return Page();
        }

        var requiredHeadings = ParseHeadings(IsEnglish ? template.RequiredHeadingsEnJson : template.RequiredHeadingsFaJson);
        var missing = requiredHeadings.Where(h => !Input.Content.Contains(h, StringComparison.OrdinalIgnoreCase)).ToList();
        if (missing.Count > 0)
        {
            ModelState.AddModelError(nameof(Input.Content),
                (IsEnglish ? "The selected template requires these headings: " : "قالب انتخاب‌شده این سرفصل‌ها را الزامی کرده است: ")
                + string.Join("، ", missing));
            ArticleId = id; return Page();
        }

        var accessLevel = CanManage ? Input.AccessLevel : category.DefaultAccessLevel;
        if (accessLevel is not (KnowledgeAccessLevels.Company or KnowledgeAccessLevels.Roles or KnowledgeAccessLevels.Groups or KnowledgeAccessLevels.Restricted))
        {
            ModelState.AddModelError(nameof(Input.AccessLevel), IsEnglish ? "Invalid access level." : "سطح دسترسی معتبر نیست.");
            ArticleId = id; return Page();
        }

        var allowedRoles = CanManage ? Input.AllowedRoles.Where(RoleOptions.Contains).Distinct(StringComparer.Ordinal).ToList() : [];
        var allowedGroups = CanManage ? Input.AllowedGroupIds.Distinct().Where(x => Groups.Any(g => g.Id == x)).ToList() : [];
        if (accessLevel == KnowledgeAccessLevels.Roles && allowedRoles.Count == 0)
        {
            ModelState.AddModelError(nameof(Input.AllowedRoles), IsEnglish ? "Choose at least one role." : "حداقل یک نقش مجاز انتخاب کنید.");
            ArticleId = id; return Page();
        }
        if (accessLevel == KnowledgeAccessLevels.Groups && allowedGroups.Count == 0)
        {
            ModelState.AddModelError(nameof(Input.AllowedGroupIds), IsEnglish ? "Choose at least one group." : "حداقل یک گروه مجاز انتخاب کنید.");
            ArticleId = id; return Page();
        }

        var now = DateTime.UtcNow;
        var isNew = article is null;
        article ??= new KnowledgeArticle
        {
            CompanyId = companyId,
            CreatedByUserId = userId,
            OwnerUserId = userId,
            CreatedAtUtc = now,
            Version = 0
        };
        if (isNew) db.KnowledgeArticles.Add(article);

        article.Title = Input.Title.Trim();
        article.CategoryId = category.Id;
        article.Category = category.Name;
        article.TemplateId = template.Id;
        article.Summary = Input.Summary.Trim();
        article.Content = Input.Content.Trim();
        article.Tags = Input.Tags.Trim();
        article.AccessLevel = accessLevel;
        article.AllowedRolesCsv = string.Join(",", allowedRoles);
        article.AllowedGroupIdsCsv = string.Join(",", allowedGroups);
        article.IsPinned = CanManage && Input.IsPinned;
        article.IsPublished = false;
        article.PublishedAtUtc = null;
        article.ApprovedAtUtc = null;
        article.ApprovedByUserId = null;
        article.CurrentApprovalStep = 0;
        article.Status = KnowledgeArticleStates.Draft;
        article.UpdatedByUserId = userId;
        article.UpdatedAtUtc = now;
        article.Version = Math.Max(1, article.Version + 1);
        await db.SaveChangesAsync(ct);

        if (Input.SubmitForApproval)
        {
            var rules = category.RequiresApproval
                ? await db.KnowledgeApprovalRules.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.IsActive && (x.CategoryId == category.Id || x.CategoryId == null))
                    .OrderBy(x => x.StepOrder).ToListAsync(ct)
                : [];
            var first = rules.FirstOrDefault();
            var stepOrder = first?.StepOrder ?? 1;
            article.Status = KnowledgeArticleStates.Submitted;
            article.CurrentApprovalStep = stepOrder;
            db.KnowledgeApprovalRecords.Add(new KnowledgeApprovalRecord
            {
                CompanyId = companyId,
                ArticleId = article.Id,
                StepOrder = stepOrder,
                ApproverRole = first?.ApproverRole ?? "CompanyAdmin",
                ApproverUserId = first?.ApproverUserId,
                Decision = "Pending",
                CreatedAtUtc = now
            });
        }

        db.KnowledgeArticleVersions.Add(new KnowledgeArticleVersion
        {
            CompanyId = companyId,
            ArticleId = article.Id,
            VersionNumber = article.Version,
            Title = article.Title,
            CategorySnapshot = category.Name,
            CategoryId = category.Id,
            TemplateId = template.Id,
            Summary = article.Summary,
            Content = article.Content,
            Tags = article.Tags,
            Status = article.Status,
            AccessLevel = article.AccessLevel,
            AllowedRolesCsv = article.AllowedRolesCsv,
            AllowedGroupIdsCsv = article.AllowedGroupIdsCsv,
            ChangeSummary = Input.ChangeSummary.Trim(),
            CreatedByUserId = userId,
            CreatedAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        return RedirectToPage("/KnowledgeBase/Details", new { id = article.Id });
    }

    private static List<string> SplitCsv(string? csv) =>
        (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}