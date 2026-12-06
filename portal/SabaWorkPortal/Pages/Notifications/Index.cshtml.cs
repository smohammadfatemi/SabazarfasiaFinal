using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Notifications;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<NotificationRow> Items { get; private set; } = [];
    public int UnreadCount { get; private set; }
    public sealed record NotificationRow(int Id, string Title, string Message, string? Link, DateTime CreatedAt, bool IsRead);

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return Forbid();
        var isActiveMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive);
        if (!isActiveMember) return Forbid();
        var query = db.Notifications.AsNoTracking()
            .Where(n => n.CompanyId == companyId && n.UserId == userId);
        UnreadCount = await query.CountAsync(n => n.ReadAt == null);
        Items = await query.OrderByDescending(n => n.CreatedAt).Take(50)
            .Select(n => new NotificationRow(n.Id, n.Title, n.Message, SafeInternalLink(n.Link), n.CreatedAt, n.ReadAt != null))
            .ToListAsync();
        return Page();
    }

    private static string? SafeInternalLink(string? link)
    {
        if (string.IsNullOrWhiteSpace(link) || !link.StartsWith("/", StringComparison.Ordinal) || link.StartsWith("//", StringComparison.Ordinal) || link.IndexOf((char)92) >= 0 || link.Any(char.IsControl)) return null;
        return Uri.TryCreate(link, UriKind.Relative, out _) ? link : null;
    }

    public async Task<IActionResult> OnPostMarkReadAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return Forbid();
        var isActiveMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive);
        if (!isActiveMember) return Forbid();
        var item = await db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.CompanyId == companyId && n.UserId == userId);
        if (item is null) return NotFound();
        if (item.ReadAt is null)
        {
            item.ReadAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMarkAllReadAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return Forbid();
        var isActiveMember = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive);
        if (!isActiveMember) return Forbid();
        var unread = await db.Notifications.Where(n => n.CompanyId == companyId && n.UserId == userId && n.ReadAt == null).ToListAsync();
        foreach (var item in unread) item.ReadAt = DateTime.UtcNow;
        if (unread.Count > 0) await db.SaveChangesAsync();
        return RedirectToPage();
    }
}
