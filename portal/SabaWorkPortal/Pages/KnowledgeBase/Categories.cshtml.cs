using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.KnowledgeBase;

[Authorize]
public sealed class CategoriesModel(PortalDbContext db) : PageModel
{
    [BindProperty] public CategoryInput Input { get; set; } = new();
    public IReadOnlyList<CategoryRow> Categories { get; private set; } = [];
    public IReadOnlyList<KnowledgeTemplate> Templates { get; private set; } = [];
    public string? Message { get; private set; }
    public bool IsEnglish => System.Globalization.CultureInfo.CurrentUICulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase);
    public IReadOnlyList<string> ApproverRoles { get; } =
    [
        "KnowledgeReviewer", "KnowledgeApprover", "QualityManager", "ProductionManager",
        "FinanceManager", "HRManager", "CompanyAdmin"
    ];

    public sealed class CategoryInput
    {
        [Required, StringLength(40)] public string Code { get; set; } = "";
        [Required, StringLength(120)] public string Name { get; set; } = "";
        [StringLength(1000)] public string Description { get; set; } = "";
        public int? ParentCategoryId { get; set; }
        public int? RequiredTemplateId { get; set; }
        [Required] public string DefaultAccessLevel { get; set; } = KnowledgeAccessLevels.Company;
        [Range(1, 3650)] public int ReviewCycleDays { get; set; } = 365;
        [Required] public string FirstApproverRole { get; set; } = "KnowledgeReviewer";
        public string? SecondApproverRole { get; set; } = "CompanyAdmin";
        [StringLength(80)] public string? OwnerRole { get; set; }
    }

    public sealed record CategoryRow(int Id, string Path, string Code, string Description, string AccessLevel, string TemplateName, int ReviewCycleDays, string ApproverPath);

    private async Task<bool> IsManagerAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return companyId is not null && !string.IsNullOrWhiteSpace(userId)
            && await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
                x.CompanyId == companyId && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin", ct);
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return;
        var categories = await db.KnowledgeCategories.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToListAsync(ct);
        var map = categories.ToDictionary(x => x.Id);
        var templates = await db.KnowledgeTemplates.AsNoTracking().Where(x => x.IsActive).ToListAsync(ct);
        Templates = templates;
        var rules = await db.KnowledgeApprovalRules.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.StepOrder).ToListAsync(ct);
        Categories = categories.Select(x =>
        {
            var template = templates.FirstOrDefault(t => t.Id == x.RequiredTemplateId);
            var steps = rules.Where(r => r.CategoryId == x.Id).OrderBy(r => r.StepOrder).Select(r => r.ApproverRole);
            return new CategoryRow(x.Id, BuildPath(x, map), x.Code, x.Description, x.DefaultAccessLevel,
                template is null ? (IsEnglish ? "Any approved template" : "هر قالب مصوب") : (IsEnglish ? template.NameEn : template.NameFa),
                x.ReviewCycleDays, string.Join(" → ", steps));
        }).ToList();
    }

    private static string BuildPath(KnowledgeCategory item, IReadOnlyDictionary<int, KnowledgeCategory> map)
    {
        var names = new Stack<string>();
        var current = item;
        var seen = new HashSet<int>();
        while (seen.Add(current.Id))
        {
            names.Push(current.Name);
            if (current.ParentCategoryId is null || !map.TryGetValue(current.ParentCategoryId.Value, out var parent)) break;
            current = parent;
        }
        return string.Join(" / ", names);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await IsManagerAsync(ct)) return Forbid();
        Message = TempData["KnowledgeCategoryNotice"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await IsManagerAsync(ct)) return Forbid();
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(userId)) return Forbid();

        await LoadAsync(ct);
        if (!ModelState.IsValid) return Page();
        if (Input.DefaultAccessLevel is not (KnowledgeAccessLevels.Company or KnowledgeAccessLevels.Restricted))
        {
            ModelState.AddModelError(nameof(Input.DefaultAccessLevel), IsEnglish ? "Category defaults can be Company or Restricted. Fine-grained role/group rules are set on the article." : "سطح دسترسی پیش‌فرض دسته فقط می‌تواند عمومی شرکت یا محدود باشد؛ محدودیت نقش و گروه در خود مقاله تنظیم می‌شود.");
            return Page();
        }
        if (await db.KnowledgeCategories.AnyAsync(x => x.CompanyId == companyId && x.Code == Input.Code.Trim(), ct))
        {
            ModelState.AddModelError(nameof(Input.Code), IsEnglish ? "This category code already exists." : "این کد دسته‌بندی قبلاً ثبت شده است.");
            return Page();
        }
        if (Input.ParentCategoryId is not null
            && !await db.KnowledgeCategories.AnyAsync(x => x.CompanyId == companyId && x.Id == Input.ParentCategoryId && x.IsActive, ct))
        {
            ModelState.AddModelError(nameof(Input.ParentCategoryId), IsEnglish ? "The selected parent category is invalid." : "دسته والد انتخاب‌شده معتبر نیست.");
            return Page();
        }
        if (Input.RequiredTemplateId is not null
            && !await db.KnowledgeTemplates.AnyAsync(x => x.Id == Input.RequiredTemplateId && x.IsActive, ct))
        {
            ModelState.AddModelError(nameof(Input.RequiredTemplateId), IsEnglish ? "The selected template is invalid." : "قالب انتخاب‌شده معتبر نیست.");
            return Page();
        }
        if (!ApproverRoles.Contains(Input.FirstApproverRole, StringComparer.Ordinal)
            || (Input.SecondApproverRole is not null && Input.SecondApproverRole.Length > 0 && !ApproverRoles.Contains(Input.SecondApproverRole, StringComparer.Ordinal)))
        {
            ModelState.AddModelError(string.Empty, IsEnglish ? "Choose valid approval roles." : "نقش‌های تأییدکننده معتبر انتخاب کنید.");
            return Page();
        }

        var now = DateTime.UtcNow;
        var category = new KnowledgeCategory
        {
            CompanyId = companyId.Value,
            ParentCategoryId = Input.ParentCategoryId,
            Code = Input.Code.Trim().ToUpperInvariant(),
            Name = Input.Name.Trim(),
            Description = Input.Description.Trim(),
            SortOrder = Categories.Count + 1,
            IsActive = true,
            DefaultAccessLevel = Input.DefaultAccessLevel,
            RequiredTemplateId = Input.RequiredTemplateId,
            RequiresApproval = true,
            ReviewCycleDays = Input.ReviewCycleDays,
            OwnerRole = string.IsNullOrWhiteSpace(Input.OwnerRole) ? null : Input.OwnerRole.Trim(),
            CreatedByUserId = userId,
            CreatedAtUtc = now
        };
        db.KnowledgeCategories.Add(category);
        await db.SaveChangesAsync(ct);

        db.KnowledgeApprovalRules.Add(new KnowledgeApprovalRule
        {
            CompanyId = companyId.Value, CategoryId = category.Id, StepOrder = 1,
            ApproverRole = Input.FirstApproverRole, IsActive = true,
            CreatedByUserId = userId, CreatedAtUtc = now
        });
        if (!string.IsNullOrWhiteSpace(Input.SecondApproverRole))
        {
            db.KnowledgeApprovalRules.Add(new KnowledgeApprovalRule
            {
                CompanyId = companyId.Value, CategoryId = category.Id, StepOrder = 2,
                ApproverRole = Input.SecondApproverRole.Trim(), IsActive = true,
                CreatedByUserId = userId, CreatedAtUtc = now
            });
        }
        await db.SaveChangesAsync(ct);
        TempData["KnowledgeCategoryNotice"] = IsEnglish ? "Category and approval route created." : "دسته‌بندی و مسیر تأیید آن با موفقیت ایجاد شد.";
        return RedirectToPage();
    }
}