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
    [BindProperty] public CorrespondenceDirection Direction { get; set; } = CorrespondenceDirection.Incoming;
    [BindProperty] public string Subject { get; set; } = "";
    [BindProperty] public string Counterparty { get; set; } = "";
    [BindProperty] public string? ExternalReference { get; set; }
    [BindProperty] public string? Department { get; set; }
    [BindProperty] public string? Body { get; set; }
    [BindProperty] public CorrespondencePriority Priority { get; set; } = CorrespondencePriority.Normal;
    [BindProperty] public bool IsConfidential { get; set; }
    public string? Notice { get; private set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<string?> GetActiveRoleAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is not > 0) return null;
        return await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await GetActiveRoleAsync();
        if (role is null && !User.IsInRole("SuperAdmin")) return Forbid();
        await LoadRecordsAsync(role);
        Notice = TempData["Notice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostRegisterAsync()
    {
        var role = await GetActiveRoleAsync();
        if (role is null && !User.IsInRole("SuperAdmin")) return Forbid();

        Subject = (Subject ?? "").Trim();
        Counterparty = (Counterparty ?? "").Trim();
        ExternalReference = string.IsNullOrWhiteSpace(ExternalReference) ? null : ExternalReference.Trim();
        Department = string.IsNullOrWhiteSpace(Department) ? null : Department.Trim();
        Body = string.IsNullOrWhiteSpace(Body) ? null : Body.Trim();

        if (!Enum.IsDefined(Direction) || !Enum.IsDefined(Priority) ||
            Subject.Length is < 3 or > 200 || Counterparty.Length is < 2 or > 160 ||
            (ExternalReference?.Length > 100) || (Department?.Length > 100) || (Body?.Length > 8000))
        {
            ModelState.AddModelError(string.Empty, "اطلاعات مکاتبه معتبر نیست یا از حد مجاز بیشتر است.");
            await LoadRecordsAsync(role);
            return Page();
        }

        var now = DateTime.UtcNow;
        var trackingNumber = $"COR-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..22].ToUpperInvariant();
        db.CorrespondenceRecords.Add(new CorrespondenceRecord
        {
            TrackingNumber = trackingNumber, Direction = Direction, Subject = Subject,
            Counterparty = Counterparty, ExternalReference = ExternalReference, Department = Department,
            Body = Body, CreatedByUserId = UserId, Priority = Priority, IsConfidential = IsConfidential,
            RegisteredAtUtc = now, UpdatedAtUtc = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "correspondence.registered",
            Description = "مکاتبه اداری ثبت شد", EntityType = nameof(CorrespondenceRecord),
            EntityId = trackingNumber, OccurredAt = now
        });

        await db.SaveChangesAsync();
        TempData["Notice"] = $"مکاتبه با شماره پیگیری {trackingNumber} ثبت شد.";
        return RedirectToPage();
    }

    private async Task LoadRecordsAsync(string? role)
    {
        var query = db.CorrespondenceRecords.AsNoTracking();
        if (!User.IsInRole("SuperAdmin") && role != "CompanyAdmin")
            query = query.Where(x => !x.IsConfidential || x.CreatedByUserId == UserId || x.AssignedToUserId == UserId);
        Records = await query.OrderByDescending(x => x.RegisteredAtUtc).Take(250).ToListAsync();
    }
}