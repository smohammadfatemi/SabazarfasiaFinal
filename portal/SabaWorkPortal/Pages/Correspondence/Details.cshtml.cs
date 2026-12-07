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
public sealed class DetailsModel(PortalDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public string? AssigneeUserId { get; set; }
    [BindProperty, StringLength(120)] public string? Department { get; set; }
    [BindProperty] public CorrespondenceStatus NextStatus { get; set; }
    [BindProperty, StringLength(12000, MinimumLength = 1)] public string ReplyBody { get; set; } = "";

    public AdministrativeCorrespondence? Letter { get; private set; }
    public IReadOnlyList<AdministrativeCorrespondenceEvent> History { get; private set; } = [];
    public IReadOnlyList<AdministrativeCorrespondence> Replies { get; private set; } = [];
    public IReadOnlyList<UserOption> Assignees { get; private set; } = [];
    public string? Notice { get; private set; }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool IsAdministrator => User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin");
    private bool CanManage(AdministrativeCorrespondence letter) => IsAdministrator
        || letter.CreatedByUserId == CurrentUserId || letter.AssignedToUserId == CurrentUserId;

    public sealed record UserOption(string Id, string Name);

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await LoadAsync(cancellationToken)) return NotFound();
        return Page();
    }

    public async Task<IActionResult> OnPostReferAsync(CancellationToken cancellationToken)
    {
        var letter = await FindAccessibleAsync(cancellationToken);
        if (letter is null) return NotFound();
        if (!CanManage(letter)) return Forbid();
        if (string.IsNullOrWhiteSpace(AssigneeUserId))
            ModelState.AddModelError(nameof(AssigneeUserId), "انتخاب مسئول ارجاع الزامی است.");
        else if (!await db.CompanyMemberships.AnyAsync(x =>
            x.CompanyId == letter.CompanyId && x.UserId == AssigneeUserId && x.IsActive, cancellationToken))
            ModelState.AddModelError(nameof(AssigneeUserId), "کاربر انتخاب‌شده عضو فعال این شرکت نیست.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        var previous = letter.Status;
        letter.AssignedToUserId = AssigneeUserId;
        if (!string.IsNullOrWhiteSpace(Department)) letter.DestinationDepartment = Department.Trim();
        letter.Status = CorrespondenceStatus.Referred;
        letter.UpdatedAtUtc = DateTime.UtcNow;
        db.AdministrativeCorrespondenceEvents.Add(NewEvent(letter, "Referred",
            $"نامه به مسئول انتخاب‌شده ارجاع شد: {letter.DestinationDepartment ?? "بدون تعیین واحد"}",
            previous, letter.Status, AssigneeUserId, letter.DestinationDepartment));
        db.Notifications.Add(new PortalNotification
        {
            CompanyId = letter.CompanyId,
            UserId = AssigneeUserId!,
            Title = "نامه جدید برای اقدام",
            Message = $"نامه {letter.RegistryNumber} به شما ارجاع شد: {letter.Subject}",
            Link = $"/Correspondence/Details/{letter.Id}",
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        TempData["CorrespondenceDetailsNotice"] = "ارجاع نامه ثبت شد و در تاریخچه گردش قرار گرفت.";
        return RedirectToPage("/Correspondence/Details", new { id = Id });
    }

    public async Task<IActionResult> OnPostStatusAsync(CancellationToken cancellationToken)
    {
        var letter = await FindAccessibleAsync(cancellationToken);
        if (letter is null) return NotFound();
        if (!CanManage(letter)) return Forbid();
        if (!Enum.IsDefined(NextStatus) || !CanTransition(letter.Status, NextStatus))
        {
            ModelState.AddModelError(string.Empty, "تغییر وضعیت انتخاب‌شده مجاز نیست.");
            await LoadAsync(cancellationToken);
            return Page();
        }

        var previous = letter.Status;
        letter.Status = NextStatus;
        letter.UpdatedAtUtc = DateTime.UtcNow;
        if (NextStatus == CorrespondenceStatus.Answered) letter.AnsweredAtUtc = DateTime.UtcNow;
        db.AdministrativeCorrespondenceEvents.Add(NewEvent(letter, "StatusChanged",
            $"وضعیت نامه از {StatusLabel(previous)} به {StatusLabel(NextStatus)} تغییر کرد.",
            previous, NextStatus, letter.AssignedToUserId, letter.DestinationDepartment));
        await db.SaveChangesAsync(cancellationToken);
        TempData["CorrespondenceDetailsNotice"] = "وضعیت نامه تغییر کرد.";
        return RedirectToPage("/Correspondence/Details", new { id = Id });
    }

    public async Task<IActionResult> OnPostReplyAsync(CancellationToken cancellationToken)
    {
        var parent = await FindAccessibleAsync(cancellationToken);
        if (parent is null) return NotFound();
        if (!CanManage(parent)) return Forbid();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(ReplyBody))
        {
            ModelState.AddModelError(nameof(ReplyBody), "متن پاسخ الزامی است.");
            await LoadAsync(cancellationToken);
            return Page();
        }

        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var replyDirection = parent.Direction switch
        {
            CorrespondenceDirection.Incoming => CorrespondenceDirection.Outgoing,
            CorrespondenceDirection.Outgoing => CorrespondenceDirection.Incoming,
            _ => CorrespondenceDirection.Internal
        };
        var replyPrefix = replyDirection switch { CorrespondenceDirection.Incoming => "IN", CorrespondenceDirection.Outgoing => "OUT", _ => "INT" };
        var replyRegistryNumber = await NextRegistryNumberAsync(replyPrefix, now, cancellationToken);
        var reply = new AdministrativeCorrespondence
        {
            RegistryNumber = replyRegistryNumber,
            Direction = replyDirection,
            Subject = $"پاسخ: {parent.Subject}"[..Math.Min(300, $"پاسخ: {parent.Subject}".Length)],
            Body = ReplyBody.Trim(),
            SenderName = User.Identity?.Name ?? CurrentUserId ?? "کاربر",
            RecipientName = parent.SenderName,
            SenderOrganization = parent.RecipientOrganization,
            RecipientOrganization = parent.SenderOrganization,
            OriginDepartment = parent.DestinationDepartment,
            DestinationDepartment = parent.OriginDepartment,
            CreatedByUserId = CurrentUserId!,
            Status = CorrespondenceStatus.Registered,
            Priority = parent.Priority,
            IsConfidential = parent.IsConfidential,
            RegisteredAtUtc = now,
            ParentCorrespondenceId = parent.Id,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.AdministrativeCorrespondences.Add(reply);
        var previousParentStatus = parent.Status;
        parent.Status = CorrespondenceStatus.Answered;
        parent.AnsweredAtUtc = now;
        parent.UpdatedAtUtc = now;
        db.AdministrativeCorrespondenceEvents.Add(NewEvent(parent, "ReplyCreated",
            $"پاسخ مرتبط با شماره {reply.RegistryNumber} ثبت شد.", previousParentStatus, parent.Status,
            parent.AssignedToUserId, parent.DestinationDepartment));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["CorrespondenceDetailsNotice"] = $"پاسخ با شماره {reply.RegistryNumber} ثبت شد.";
        return RedirectToPage("/Correspondence/Details", new { id = Id });
    }

    private async Task<string> NextRegistryNumberAsync(string prefix, DateTime now, CancellationToken cancellationToken)
    {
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

    private async Task<bool> LoadAsync(CancellationToken cancellationToken)
    {
        Notice = TempData["CorrespondenceDetailsNotice"] as string;
        Letter = await FindAccessibleAsync(cancellationToken);
        if (Letter is null) return false;
        History = await db.AdministrativeCorrespondenceEvents.AsNoTracking()
            .Where(x => x.CorrespondenceId == Id)
            .OrderByDescending(x => x.OccurredAtUtc).ToListAsync(cancellationToken);
        Replies = await db.AdministrativeCorrespondences.AsNoTracking()
            .Where(x => x.ParentCorrespondenceId == Id
                && (!x.IsConfidential || IsAdministrator
                    || x.CreatedByUserId == CurrentUserId || x.AssignedToUserId == CurrentUserId))
            .OrderByDescending(x => x.RegisteredAtUtc).ToListAsync(cancellationToken);
        Assignees = await (from membership in db.CompanyMemberships.AsNoTracking()
                           join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
                           where membership.CompanyId == Letter.CompanyId && membership.IsActive
                           orderby user.DisplayName
                           select new UserOption(user.Id, user.DisplayName))
            .ToListAsync(cancellationToken);
        return true;
    }

    private async Task<AdministrativeCorrespondence?> FindAccessibleAsync(CancellationToken cancellationToken)
    {
        var letter = await db.AdministrativeCorrespondences.FirstOrDefaultAsync(x => x.Id == Id, cancellationToken);
        if (letter is null) return null;
        if (letter.IsConfidential && !IsAdministrator
            && letter.CreatedByUserId != CurrentUserId && letter.AssignedToUserId != CurrentUserId)
            return null;
        return letter;
    }

    private AdministrativeCorrespondenceEvent NewEvent(
        AdministrativeCorrespondence letter, string eventType, string description,
        CorrespondenceStatus? previous, CorrespondenceStatus? next, string? assignee, string? department)
        => new()
        {
            CompanyId = letter.CompanyId,
            CorrespondenceId = letter.Id,
            ActorUserId = CurrentUserId!,
            EventType = eventType,
            Description = description,
            PreviousStatus = previous,
            NewStatus = next,
            AssignedToUserId = assignee,
            Department = department,
            OccurredAtUtc = DateTime.UtcNow
        };

    private static bool CanTransition(CorrespondenceStatus current, CorrespondenceStatus next)
        => current switch
        {
            CorrespondenceStatus.Registered => next is CorrespondenceStatus.InReview or CorrespondenceStatus.AwaitingResponse or CorrespondenceStatus.Cancelled,
            CorrespondenceStatus.InReview => next is CorrespondenceStatus.Referred or CorrespondenceStatus.AwaitingResponse or CorrespondenceStatus.Answered or CorrespondenceStatus.Archived or CorrespondenceStatus.Cancelled,
            CorrespondenceStatus.Referred => next is CorrespondenceStatus.InReview or CorrespondenceStatus.AwaitingResponse or CorrespondenceStatus.Answered or CorrespondenceStatus.Archived or CorrespondenceStatus.Cancelled,
            CorrespondenceStatus.AwaitingResponse => next is CorrespondenceStatus.InReview or CorrespondenceStatus.Referred or CorrespondenceStatus.Answered or CorrespondenceStatus.Cancelled,
            CorrespondenceStatus.Answered => next is CorrespondenceStatus.InReview or CorrespondenceStatus.Archived,
            _ => false
        };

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
}
