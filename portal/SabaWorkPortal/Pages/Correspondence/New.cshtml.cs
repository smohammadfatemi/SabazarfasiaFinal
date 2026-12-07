using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Correspondence;

[Authorize]
public sealed class NewModel(PortalDbContext db, ICompanyScope companyScope) : PageModel
{
    [BindProperty, Required, StringLength(40)] public string ReferenceNumber { get; set; } = "";
    [BindProperty, Required] public string Direction { get; set; } = "Incoming";
    [BindProperty, Required, StringLength(200)] public string Subject { get; set; } = "";
    [BindProperty, Required, StringLength(160)] public string SenderName { get; set; } = "";
    [BindProperty, Required, StringLength(160)] public string RecipientName { get; set; } = "";
    [BindProperty, StringLength(80)] public string? ExternalReference { get; set; }
    [BindProperty, DataType(DataType.Date)] public DateTime DocumentDate { get; set; } = DateTime.Today;
    [BindProperty, DataType(DataType.Date)] public DateTime? DueDate { get; set; }
    [BindProperty, Required] public string Priority { get; set; } = "Normal";
    [BindProperty, StringLength(4000)] public string Summary { get; set; } = "";

    public IActionResult OnGet() => companyScope.CompanyId is > 0 ? Page() : RedirectToPage("/Companies/Select");

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        ReferenceNumber = (ReferenceNumber ?? "").Trim();
        Subject = (Subject ?? "").Trim();
        SenderName = (SenderName ?? "").Trim();
        RecipientName = (RecipientName ?? "").Trim();
        ExternalReference = string.IsNullOrWhiteSpace(ExternalReference) ? null : ExternalReference.Trim();
        Summary = (Summary ?? "").Trim();

        if (Direction is not ("Incoming" or "Outgoing" or "Internal"))
            ModelState.AddModelError(nameof(Direction), "نوع مکاتبه معتبر نیست.");
        if (Priority is not ("Normal" or "High" or "Urgent"))
            ModelState.AddModelError(nameof(Priority), "اولویت انتخاب‌شده معتبر نیست.");
        if (DueDate.HasValue && DueDate.Value.Date < DocumentDate.Date)
            ModelState.AddModelError(nameof(DueDate), "موعد پیگیری نمی‌تواند قبل از تاریخ نامه باشد.");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        if (ModelState.IsValid && await db.CorrespondenceRecords.AsNoTracking()
            .AnyAsync(x => x.ReferenceNumber == ReferenceNumber, cancellationToken))
            ModelState.AddModelError(nameof(ReferenceNumber), "این شماره ثبت قبلاً در دبیرخانه شرکت ثبت شده است.");

        if (!ModelState.IsValid) return Page();

        var now = DateTime.UtcNow;
        db.CorrespondenceRecords.Add(new CorrespondenceRecord
        {
            CompanyId = companyId, ReferenceNumber = ReferenceNumber, Direction = Direction,
            Subject = Subject, SenderName = SenderName, RecipientName = RecipientName,
            ExternalReference = ExternalReference,
            DocumentDateUtc = DateTime.SpecifyKind(DocumentDate.Date, DateTimeKind.Utc),
            RegisteredAtUtc = now,
            DueAtUtc = DueDate.HasValue ? DateTime.SpecifyKind(DueDate.Value.Date, DateTimeKind.Utc) : null,
            Status = "Registered", Priority = Priority, Summary = Summary, CreatedByUserId = userId,
            CreatedAtUtc = now, UpdatedAtUtc = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId, UserId = userId, ActionKey = "correspondence.record.created",
            Description = "ثبت مکاتبه " + ReferenceNumber + " با موضوع «" + Subject + "»",
            EntityType = nameof(CorrespondenceRecord), EntityId = ReferenceNumber, OccurredAt = now
        });
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage("Index");
    }
}
