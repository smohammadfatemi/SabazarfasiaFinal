using System.Globalization;
using System.Text.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.KnowledgeBase;

[Authorize]
public sealed class TemplatesModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<TemplateRow> Templates { get; private set; } = [];
    public bool IsEnglish => CultureInfo.CurrentUICulture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase);
    public sealed record TemplateRow(string Code, string Name, string Description, int Version, IReadOnlyList<string> Headings);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(userId)
            || !await db.CompanyMemberships.AsNoTracking().AnyAsync(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive, ct))
            return Forbid();

        var templates = await db.KnowledgeTemplates.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Code).ThenBy(x => x.Version).ToListAsync(ct);
        Templates = templates.Select(x =>
        {
            List<string> headings;
            try { headings = JsonSerializer.Deserialize<List<string>>(IsEnglish ? x.RequiredHeadingsEnJson : x.RequiredHeadingsFaJson) ?? []; }
            catch (JsonException) { headings = []; }
            return new TemplateRow(x.Code, IsEnglish ? x.NameEn : x.NameFa,
                IsEnglish ? x.DescriptionEn : x.DescriptionFa, x.Version, headings);
        }).ToList();
        return Page();
    }
}