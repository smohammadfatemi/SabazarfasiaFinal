using System.Linq.Expressions;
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
    public IReadOnlyList<CorrespondenceRecord> Records { get; private set; } = [];

    [BindProperty] public CorrespondenceDirection Direction { get; set; }
    [BindProperty] public string Subject { get; set; } = "";
    [BindProperty] public string Counterparty { get; set; } = "";
    [BindProperty] public string? ExternalReference { get; set; }
    [BindProperty] public string? Department { get; set; }
    [BindProperty] public string? Body { get; set; }
    [BindProperty] public CorrespondencePriority Priority { get; set; }
    [BindProperty] public bool IsConfidential { get; set; }

    public string? Notice { get; private set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public static Expression<Func<CorrespondenceRecord, bool>> VisibilityFor(string userId)
        => record => !record.IsConfidential
            || record.CreatedByUserId == userId
            || record.AssignedToUserId == userId;

    public static bool CanManage(CorrespondenceRecord record, string userId, bool isCompanyAdmin)
        => isCompanyAdmin || record.CreatedByUserId == userId || record.AssignedToUserId == userId;

    public static string CreateTrackingNumber(DateTime utcNow, Guid token)
        => $"COR-{utcNow:yyyyMMdd}-{token:N}"[..40].ToUpperInvariant();

    private async Task<bool> HasActiveMembershipAsync()
        => db.CurrentCompanyId is > 0
            && !string.IsNullOrWhiteSpace(UserId)
            && await db.CompanyMemberships.AnyAsync(x =>
                x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive);

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await HasActiveMembershipAsync()) return Forbid();

        Records = await db.CorrespondenceRecords
            .AsNoTracking()
            .Where(VisibilityFor(UserId))
            .OrderByDescending(x => x.RegisteredAtUtc)
            .Take(250)
            .ToListAsync();

        Notice = TempData["Notice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostRegisterAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await HasActiveMembershipAsync()) return Forbid();

        Subject = (Subject ?? "").Trim();
        Counterparty = (Counterparty ?? "").Trim();
        ExternalReference = string.IsNullOrWhiteSpace(ExternalReference) ? null : ExternalReference.Trim();
        Department = string.IsNullOrWhiteSpace(Department) ? null : Department.Trim();
        Body = string.IsNullOrWhiteSpace(Body) ? null : Body.Trim();

        if (!Enum.IsDefined(Direction)
            || !Enum.IsDefined(Priority)
            || Subject.Length is < 3 or > 200
            || Counterparty.Length is < 2 or > 160
            || ExternalReference?.Length > 100
            || Department?.Length > 100
            || Body?.Length > 8000)
            return BadRequest();

        var now = DateTime.UtcNow;
        var item = new CorrespondenceRecord
        {
            TrackingNumber = CreateTrackingNumber(now, Guid.NewGuid()),
            Direction = Direction,
            Subject = Subject,
            Counterparty = Counterparty,
            ExternalReference = ExternalReference,
            Department = Department,
            Body = Body,
            CreatedByUserId = UserId,
            Priority = Priority,
            IsConfidential = IsConfidential,
            RegisteredAtUtc = now,
            UpdatedAtUtc = now
        };

        db.CorrespondenceRecords.Add(item);
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = "correspondence.registered",
            Description = "Correspondence registered",
            EntityType = nameof(CorrespondenceRecord),
            EntityId = item.TrackingNumber,
            OccurredAt = now
        });

        await db.SaveChangesAsync();
        TempData["Notice"] = $"مکاتبه با شناسه پیگیری {item.TrackingNumber} ثبت شد.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostChangeStatusAsync(int id, CorrespondenceStatus status)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await HasActiveMembershipAsync()) return Forbid();
        if (!Enum.IsDefined(status)) return BadRequest();
        var item = await db.CorrespondenceRecords.Where(VisibilityFor(UserId)).FirstOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        if (!CanManage(item, UserId, User.IsInRole("CompanyAdmin") || User.IsInRole("SuperAdmin"))) return Forbid();
        var previous = item.Status;
        if (previous == status) return RedirectToPage();
        var now = DateTime.UtcNow;
        item.Status = status;
        item.UpdatedAtUtc = now;
        db.ActivityLogs.Add(new PortalActivityLog { UserId = UserId, ActionKey = "correspondence.status_changed", Description = $"Correspondence {item.TrackingNumber}: {previous} -> {status}", EntityType = nameof(CorrespondenceRecord), EntityId = item.TrackingNumber, OccurredAt = now });
        await db.SaveChangesAsync();
        TempData["Notice"] = "وضعیت مکاتبه به‌روزرسانی شد.";
        return RedirectToPage();
    }}