using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Correspondence;

[Authorize]
public sealed class IndexModel(PortalDbContext db, ICompanyScope companyScope) : PageModel
{
    public sealed record CorrespondenceRow(string ReferenceNumber, string Direction, string Subject, string SenderName, string RecipientName, DateTime RegisteredAtUtc, string Status, string Priority);
    public IReadOnlyList<CorrespondenceRow> Records { get; private set; } = [];
    public string Search { get; private set; } = "";
    public int IncomingCount { get; private set; }
    public int OutgoingCount { get; private set; }
    public int InternalCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? q, CancellationToken cancellationToken)
    {
        if (companyScope.CompanyId is not > 0) return RedirectToPage("/Companies/Select");
        Search = (q ?? "").Trim();
        var query = db.CorrespondenceRecords.AsNoTracking();
        IncomingCount = await query.CountAsync(x => x.Direction == "Incoming", cancellationToken);
        OutgoingCount = await query.CountAsync(x => x.Direction == "Outgoing", cancellationToken);
        InternalCount = await query.CountAsync(x => x.Direction == "Internal", cancellationToken);
        if (Search.Length > 0)
            query = query.Where(x => x.ReferenceNumber.Contains(Search) || x.Subject.Contains(Search)
                || x.SenderName.Contains(Search) || x.RecipientName.Contains(Search));
        Records = await query.OrderByDescending(x => x.RegisteredAtUtc).Take(150)
            .Select(x => new CorrespondenceRow(x.ReferenceNumber, x.Direction, x.Subject, x.SenderName,
                x.RecipientName, x.RegisteredAtUtc, x.Status, x.Priority)).ToListAsync(cancellationToken);
        return Page();
    }
}
