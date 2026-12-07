using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Correspondence;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    private const int PageSize = 25;
    [BindProperty, Required, StringLength(300, MinimumLength = 3)] public string Subject { get; set; } = "";
    [BindProperty, Required, StringLength(12000)] public string Body { get; set; } = "";
    [BindProperty, Required, StringLength(200)] public string SenderName { get; set; } = "";
    [BindProperty, Required, StringLength(200)] public string RecipientName { get; set; } = "";
    [BindProperty, StringLength(200)] public string? SenderOrganization { get; set; }
    [BindProperty, StringLength(200)] public string? RecipientOrganization { get; set; }
    [BindProperty, StringLength(120)] public string? DestinationDepartment { get; set; }
    [BindProperty] public CorrespondenceDirection Direction { get; set; } = CorrespondenceDirection.Incoming;
    [BindProperty] public CorrespondencePriority Priority { get; set; } = CorrespondencePriority.Normal;
    [BindProperty] public bool IsConfidential { get; set; }
    [BindProperty] public DateTime? DueAt { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public CorrespondenceDirection? DirectionFilter { get; set; }
    [BindProperty(SupportsGet = true)] public CorrespondenceStatus? StatusFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;

    public IReadOnlyList<AdministrativeCorrespondence> Letters { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int IncomingCount { get; private set; }
    public int OutgoingCount { get; private set; }
    public int PendingCount { get; private set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public string? Notice { get; private set; }
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool CanSeeConfidential => User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostRegisterAsync(CancellationToken cancellationToken)
    {
        if (db.CurrentCompanyId is not > 0 || string.IsNullOrWhiteSpace(CurrentUserId)) return Forbid();
        if (!Enum.IsDefined(Direction) || !Enum.IsDefined(Priority))
            ModelState.AddModelError(string.Empty, "نوع یا اولویت نامه معتبر نیست.");
        if (DueAt.HasValue && DueAt.Value < DateTime.Now.AddMinutes(-5))
            ModelState.AddModelError(nameof(DueAt), "موعد اقدام نمی‌تواند در گذشته باشد.");
        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        var now = DateTime.UtcNow;
        var prefix = Direction switch { CorrespondenceDirection.Incoming => "IN", CorrespondenceDirection.Outgoing => "OUT", _ => "INT" };
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var registryNumber = await NextRegistryNumberAsync(prefix, now, cancellationToken);
        var letter = new AdministrativeCorrespondence
        {
            RegistryNumber = registryNumber,
            Direction = Direction, Subject = Subject.Trim(), Body = Body.Trim(),
            SenderName = SenderName.Trim(), RecipientName = RecipientName.Trim(),
            SenderOrganization = Clean(SenderOrganization), RecipientOrganization = Clean(RecipientOrganization),
            DestinationDepartment = Clean(DestinationDepartment), CreatedByUserId = CurrentUserId,
            Status = CorrespondenceStatus.Registered, Priority = Priority, IsConfidential = IsConfidential,
            RegisteredAtUtc = now, DueAtUtc = DueAt?.ToUniversalTime(), CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.AdministrativeCorrespondences.Add(letter);
        await db.SaveChangesAsync(cancellationToken);
        db.AdministrativeCorrespondenceEvents.Add(new AdministrativeCorrespondenceEvent
        {
            CompanyId = letter.CompanyId,
            CorrespondenceId = letter.Id,
            ActorUserId = CurrentUserId,
            EventType = "Registered",
            Description = "نامه در دبیرخانه ثبت شد.",
            NewStatus = CorrespondenceStatus.Registered,
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["CorrespondenceNotice"] = $"نامه با شماره ثبت {letter.RegistryNumber} ثبت شد."; 
        return RedirectToPage("/Correspondence/Index");
    }

    private async Task<string> NextRegistryNumberAsync(string prefix, DateTime now, CancellationToken cancellationToken)
    {
        // Called inside a serializable transaction; the tenant-scoped indexed range
        // prevents concurrent registrations from receiving the same daily number.
        var stem = $"{prefix}-{now:yyyyMMdd}-";
        var existing = await db.AdministrativeCorrespondences.AsNoTracking()
            .Where(x => x.RegistryNumber.StartsWith(stem))
            .Select(x => x.RegistryNumber)
            .ToListAsync(cancellationToken);
        var maximum = existing
            .Select(value => value.StartsWith(stem, StringComparison.Ordinal)
                && int.TryParse(value.AsSpan(stem.Length), System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max();
        if (maximum == int.MaxValue) throw new InvalidOperationException("شماره‌های ثبت این روز به حد مجاز رسیده‌اند.");
        return $"{stem}{maximum + 1:D6}";
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Notice = TempData["CorrespondenceNotice"] as string;
        Search = (Search ?? "").Trim();
        if (Search.Length > 100) Search = Search[..100];
        PageNumber = Math.Max(1, PageNumber);
        var userId = CurrentUserId;
        var query = db.AdministrativeCorrespondences.AsNoTracking();
        if (!CanSeeConfidential)
            query = query.Where(x => !x.IsConfidential || x.CreatedByUserId == userId || x.AssignedToUserId == userId);
        if (DirectionFilter.HasValue) query = query.Where(x => x.Direction == DirectionFilter.Value);
        if (StatusFilter.HasValue) query = query.Where(x => x.Status == StatusFilter.Value);
        if (!string.IsNullOrWhiteSpace(Search))
            query = query.Where(x => x.RegistryNumber.Contains(Search) || x.Subject.Contains(Search)
                || x.SenderName.Contains(Search) || x.RecipientName.Contains(Search));
        TotalCount = await query.CountAsync(cancellationToken);
        PageNumber = Math.Min(PageNumber, Math.Max(1, TotalPages));
        Letters = await query.OrderByDescending(x => x.RegisteredAtUtc).ThenByDescending(x => x.Id)
            .Skip((PageNumber - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);

        var visible = db.AdministrativeCorrespondences.AsNoTracking();
        if (!CanSeeConfidential)
            visible = visible.Where(x => !x.IsConfidential || x.CreatedByUserId == userId || x.AssignedToUserId == userId);
        IncomingCount = await visible.CountAsync(x => x.Direction == CorrespondenceDirection.Incoming, cancellationToken);
        OutgoingCount = await visible.CountAsync(x => x.Direction == CorrespondenceDirection.Outgoing, cancellationToken);
        PendingCount = await visible.CountAsync(x => x.Status != CorrespondenceStatus.Answered
            && x.Status != CorrespondenceStatus.Archived && x.Status != CorrespondenceStatus.Cancelled, cancellationToken);
    }

    public static string StatusLabel(CorrespondenceStatus status) => status switch
    {
        CorrespondenceStatus.Draft => "پیش‌نویس",
        CorrespondenceStatus.Registered => "ثبت‌شده",
        CorrespondenceStatus.InReview => "در بررسی",
        CorrespondenceStatus.Referred => "ارجاع‌شده",
        CorrespondenceStatus.AwaitingResponse => "منتظر پاسخ",
        CorrespondenceStatus.Answered => "پاسخ داده‌شده",
        CorrespondenceStatus.Archived => "بایگانی‌شده",
        _ => "لغوشده"
    };

    public static string PriorityLabel(CorrespondencePriority priority) => priority switch
    {
        CorrespondencePriority.Important => "مهم",
        CorrespondencePriority.Urgent => "فوری",
        CorrespondencePriority.Immediate => "آنی",
        _ => "عادی"
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

