using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Requests;

[Authorize]
[EnableRateLimiting("RequestCreation")]
public class NewModel(PortalDbContext db) : PageModel
{
    [BindProperty] public string Category { get; set; } = "";
    [BindProperty] public string Subject { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public string Department { get; set; } = "";
    [BindProperty] public string DeviceOrAsset { get; set; } = "";
    [BindProperty] public TicketPriority Priority { get; set; } = TicketPriority.معمولی;

    public async Task<IActionResult> OnPostAsync()
    {
        var categories = new[] { "کامپیوتر و لپ‌تاپ", "شبکه و اینترنت", "نرم‌افزار و نصب", "حساب کاربری و ایمیل", "پرینتر", "تجهیزات و سخت‌افزار", "سایر" };
        if (!categories.Contains(Category, StringComparer.Ordinal))
            ModelState.AddModelError(nameof(Category), "نوع خدمت انتخاب‌شده معتبر نیست.");
        if (string.IsNullOrWhiteSpace(Subject) || Subject.Trim().Length > 160)
            ModelState.AddModelError(nameof(Subject), "عنوان الزامی است و باید حداکثر ۱۶۰ نویسه باشد.");
        if (string.IsNullOrWhiteSpace(Description) || Description.Trim().Length > 4000)
            ModelState.AddModelError(nameof(Description), "شرح درخواست الزامی است و باید حداکثر ۴۰۰۰ نویسه باشد.");
        if (!Enum.IsDefined(Priority))
            ModelState.AddModelError(nameof(Priority), "اولویت معتبر نیست.");
        if ((Department?.Length ?? 0) > 120 || (DeviceOrAsset?.Length ?? 0) > 160)
            ModelState.AddModelError(string.Empty, "اطلاعات واحد یا دستگاه بیش از حد طولانی است.");

        if (!ModelState.IsValid) return Page();
        var requesterId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(requesterId)) return Challenge();

        var ticket = new ServiceRequest
        {
            TicketCode = $"IT-{DateTime.UtcNow:yyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            RequesterId = requesterId,
            Category = Category,
            Subject = Subject.Trim(),
            Description = Description.Trim(),
            Department = (Department ?? "").Trim(),
            DeviceOrAsset = (DeviceOrAsset ?? "").Trim(),
            Priority = Priority,
            Status = TicketStatus.ثبت_شده
        };
        db.ServiceRequests.Add(ticket);
        db.ActivityLogs.Add(new PortalActivityLog { UserId = requesterId, ActionKey = "request.created", Description = $"درخواست IT با کد {ticket.TicketCode} ثبت شد.", EntityType = "ServiceRequest", EntityId = ticket.TicketCode, OccurredAt = DateTime.UtcNow });
        var createdAt = DateTime.UtcNow;
        db.Notifications.Add(new PortalNotification
        {
            UserId = requesterId,
            Title = "درخواست فناوری اطلاعات ثبت شد",
            Message = $"درخواست «{ticket.Subject}» با کد {ticket.TicketCode} ثبت شد و در صف بررسی قرار گرفت.",
            Link = "/Requests",
            CreatedAt = createdAt
        });

        // Notify only active IT members of the current tenant. CompanyId is assigned
        // by PortalDbContext's tenant write boundary for every notification.
        var itMemberIds = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == db.CurrentCompanyId && m.IsActive
                && (m.Role == "Technician" || m.Role == "CompanyAdmin")
                && m.UserId != requesterId)
            .Select(m => m.UserId)
            .Distinct()
            .ToListAsync();

        foreach (var memberId in itMemberIds)
        {
            db.Notifications.Add(new PortalNotification
            {
                UserId = memberId,
                Title = "درخواست IT جدید",
                Message = $"درخواست «{ticket.Subject}» با کد {ticket.TicketCode} در صف رسیدگی قرار گرفت.",
                Link = $"/Technician/Index?Search={Uri.EscapeDataString(ticket.TicketCode)}",
                CreatedAt = createdAt
            });
        }

        await db.SaveChangesAsync();
        return RedirectToPage("/Requests/Details", new { code = ticket.TicketCode });
    }
}
