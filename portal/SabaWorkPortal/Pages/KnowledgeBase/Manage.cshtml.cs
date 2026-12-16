using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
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

    public sealed class ArticleInput
    {
        [Required, StringLength(200)] public string Title { get; set; } = "";
        [Required, StringLength(80)] public string Category { get; set; } = "عمومی";
        [StringLength(1000)] public string Summary { get; set; } = "";
        [Required] public string Content { get; set; } = "";
        [StringLength(500)] public string Tags { get; set; } = "";
        public bool IsPublished { get; set; }
        public bool IsPinned { get; set; }
    }

    private async Task<bool> IsManagerAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return companyId is not null && !string.IsNullOrWhiteSpace(userId)
            && await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
                x.CompanyId == companyId && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin", ct);
    }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken ct)
    {
        if (!await IsManagerAsync(ct)) return Forbid();
        if (id is null) return Page();
        var article = await db.KnowledgeArticles.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (article is null) return NotFound();
        ArticleId = article.Id;
        Input = new() { Title = article.Title, Category = article.Category, Summary = article.Summary,
            Content = article.Content, Tags = article.Tags, IsPublished = article.IsPublished, IsPinned = article.IsPinned };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id, CancellationToken ct)
    {
        if (!await IsManagerAsync(ct)) return Forbid();
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(userId)) return Forbid();
        if (!ModelState.IsValid) { ArticleId = id; return Page(); }
        var now = DateTime.UtcNow;
        KnowledgeArticle article;
        if (id is null)
        {
            article = new() { CompanyId = companyId.Value, CreatedByUserId = userId, CreatedAtUtc = now };
            db.KnowledgeArticles.Add(article);
        }
        else
        {
            article = await db.KnowledgeArticles.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new InvalidOperationException("مقاله موردنظر پیدا نشد.");
        }
        article.Title = Input.Title.Trim();
        article.Category = Input.Category.Trim();
        article.Summary = Input.Summary.Trim();
        article.Content = Input.Content.Trim();
        article.Tags = Input.Tags.Trim();
        article.IsPinned = Input.IsPinned;
        article.IsPublished = Input.IsPublished;
        article.UpdatedByUserId = userId;
        article.UpdatedAtUtc = now;
        article.PublishedAtUtc = Input.IsPublished ? article.PublishedAtUtc ?? now : null;
        await db.SaveChangesAsync(ct);
        return RedirectToPage("/KnowledgeBase/Details", new { id = article.Id });
    }
}