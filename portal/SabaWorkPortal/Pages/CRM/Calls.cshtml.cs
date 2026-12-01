using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class CallsModel(PortalDbContext db) : PageModel
{
    public sealed record ExtensionRow(string Extension, int Total, int Answered, int Missed, int AnswerRate);
    public sealed record RecentCallRow(DateTime StartedAtUtc, string Caller, string Called, string? Extension,
        string Direction, string Disposition, int DurationSeconds, string? CustomerName);

    [BindProperty(SupportsGet = true)]
    public int Days { get; set; } = 30;

    [BindProperty(SupportsGet = true)]
    public string DirectionFilter { get; set; } = "all";

    public DateTime SinceUtc { get; private set; }
    public int TotalCalls { get; private set; }
    public int AnsweredCalls { get; private set; }
    public int MissedCalls { get; private set; }
    public int InboundCalls { get; private set; }
    public int OutboundCalls { get; private set; }
    public int InternalCalls { get; private set; }
    public int UnlinkedCalls { get; private set; }
    public double AverageAnsweredSeconds { get; private set; }
    public int AnswerRate => TotalCalls == 0 ? 0 : (int)Math.Round(AnsweredCalls * 100d / TotalCalls);
    public IReadOnlyList<ExtensionRow> Extensions { get; private set; } = [];
    public IReadOnlyList<RecentCallRow> RecentCalls { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (db.CurrentCompanyId is null) return Forbid();
        if (Days is not (7 or 30 or 90)) Days = 30;
        if (DirectionFilter is not ("all" or "inbound" or "outbound" or "internal")) DirectionFilter = "all";

        var now = DateTime.UtcNow;
        SinceUtc = now.AddDays(-Days);
        var calls = db.VoipCalls.AsNoTracking().Where(x => x.StartedAtUtc >= SinceUtc && x.StartedAtUtc <= now);
        if (DirectionFilter != "all")
            calls = calls.Where(x => x.Direction == DirectionFilter);

        TotalCalls = await calls.CountAsync(cancellationToken);
        AnsweredCalls = await calls.CountAsync(x => x.Disposition == "ANSWERED", cancellationToken);
        MissedCalls = await calls.CountAsync(x =>
            x.Disposition == "NO ANSWER" || x.Disposition == "BUSY" ||
            x.Disposition == "FAILED" || x.Disposition == "CONGESTION" ||
            x.Disposition == "CHANUNAVAIL", cancellationToken);
        InboundCalls = await calls.CountAsync(x => x.Direction == "inbound", cancellationToken);
        OutboundCalls = await calls.CountAsync(x => x.Direction == "outbound", cancellationToken);
        InternalCalls = await calls.CountAsync(x => x.Direction == "internal", cancellationToken);
        UnlinkedCalls = await calls.CountAsync(x => x.CustomerId == null, cancellationToken);
        AverageAnsweredSeconds = await calls.Where(x => x.Disposition == "ANSWERED")
            .Select(x => (double?)x.DurationSeconds).AverageAsync(cancellationToken) ?? 0;

        var extensionGroups = await calls
            .GroupBy(x => x.Extension ?? "نامشخص")
            .Select(g => new
            {
                Extension = g.Key,
                Total = g.Count(),
                Answered = g.Count(x => x.Disposition == "ANSWERED"),
                Missed = g.Count(x => x.Disposition == "NO ANSWER" || x.Disposition == "BUSY" ||
                    x.Disposition == "FAILED" || x.Disposition == "CONGESTION" || x.Disposition == "CHANUNAVAIL")
            })
            .OrderByDescending(x => x.Total)
            .Take(12)
            .ToListAsync(cancellationToken);

        Extensions = extensionGroups.Select(x => new ExtensionRow(
            x.Extension, x.Total, x.Answered, x.Missed,
            x.Total == 0 ? 0 : (int)Math.Round(x.Answered * 100d / x.Total))).ToArray();

        RecentCalls = await calls
            .OrderByDescending(x => x.StartedAtUtc)
            .Take(20)
            .Select(x => new RecentCallRow(
                x.StartedAtUtc, x.CallerNumber, x.CalledNumber, x.Extension,
                x.Direction, x.Disposition, x.DurationSeconds,
                x.Customer == null ? null : x.Customer.Name))
            .ToListAsync(cancellationToken);

        return Page();
    }
}
