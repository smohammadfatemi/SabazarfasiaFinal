using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class LeaveModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<PersonnelRecord> People { get; private set; } = [];
    public IReadOnlyList<PersonnelLeaveRequest> Entries { get; private set; } = [];
    public bool CanManage { get; private set; }
    public int? SelectedPersonId { get; private set; }

    [BindProperty] public int PersonnelId { get; set; }
    [BindProperty] public string LeaveType { get; set; } = "استحقاقی";
    [BindProperty] public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [BindProperty] public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [BindProperty] public decimal RequestedDays { get; set; } = 1;
    [BindProperty] public string Reason { get; set; } = "";

    private async Task<string?> RoleAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || db.CurrentCompanyId is not int companyId) return null;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private async Task<bool> AccessAsync()
    {
        if (db.CurrentCompanyId is null) return false;
        var role = await RoleAsync();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "HRManager";
        return CanManage;
    }

    private async Task LoadAsync(int? personId)
    {
        People = await db.Personnel.AsNoTracking()
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName).Take(500).ToListAsync();
        SelectedPersonId = personId;
        var query = db.PersonnelLeaveRequests.AsNoTracking();
        if (personId.HasValue) query = query.Where(x => x.PersonnelId == personId.Value);
        Entries = await query.OrderByDescending(x => x.RequestedAtUtc).Take(300).ToListAsync();
    }

    public async Task<IActionResult> OnGetAsync(int? personnelId)
    {
        if (!await AccessAsync()) return Forbid();
        await LoadAsync(personnelId);
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (!await AccessAsync()) return Forbid();
        LeaveType = (LeaveType ?? "").Trim();
        Reason = (Reason ?? "").Trim();
        var personExists = await db.Personnel.AnyAsync(x => x.Id == PersonnelId);
        if (!personExists || LeaveType.Length is < 1 or > 40 || Reason.Length is < 1 or > 1000
            || EndDate < StartDate || RequestedDays <= 0 || RequestedDays > 366)
        {
            ModelState.AddModelError(string.Empty, "اطلاعات درخواست مرخصی معتبر نیست.");
            await LoadAsync(PersonnelId > 0 ? PersonnelId : null);
            return Page();
        }

        db.PersonnelLeaveRequests.Add(new PersonnelLeaveRequest
        {
            CompanyId = db.CurrentCompanyId!.Value,
            PersonnelId = PersonnelId,
            LeaveType = LeaveType,
            StartDate = StartDate,
            EndDate = EndDate,
            RequestedDays = RequestedDays,
            Reason = Reason,
            RequestedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { personnelId = PersonnelId });
    }

    public async Task<IActionResult> OnPostReviewAsync(int id, bool approve, string? reviewNote)
    {
        if (!await AccessAsync()) return Forbid();
        var entry = await db.PersonnelLeaveRequests.SingleOrDefaultAsync(x => x.Id == id);
        if (entry is null) return NotFound();
        if (entry.Status != PersonnelLeaveStatus.Pending) return BadRequest("این درخواست قبلاً بررسی شده است.");
        reviewNote = string.IsNullOrWhiteSpace(reviewNote) ? null : reviewNote.Trim();
        if (reviewNote?.Length > 1000) return BadRequest("توضیحات بیش از حد مجاز است.");
        entry.Status = approve ? PersonnelLeaveStatus.Approved : PersonnelLeaveStatus.Rejected;
        entry.ReviewedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        entry.ReviewedAtUtc = DateTime.UtcNow;
        entry.ReviewNote = reviewNote;
        await db.SaveChangesAsync();
        return RedirectToPage(new { personnelId = entry.PersonnelId });
    }
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]