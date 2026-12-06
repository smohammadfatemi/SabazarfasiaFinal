using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Technician;

[Authorize]
public sealed class TicketModel(PortalDbContext db) : PageModel
{
    public ServiceRequest? Ticket { get; private set; }
    public string RequesterName { get; private set; } = "";
    public IReadOnlyList<MessageRow> Messages { get; private set; } = [];
    public string? Feedback { get; private set; }
    public ServiceRequestSlaEvaluation? Sla { get; private set; }

    [BindProperty]
    public string Body { get; set; } = "";

    [BindProperty]
    public bool IsInternal { get; set; }

    public sealed record MessageRow(int Id, string Body, bool IsInternal, DateTime CreatedAtUtc, string AuthorName);

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> CanOperateAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is null) return false;
        return User.IsInRole("SuperAdmin")
            || await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking().AnyAsync(m =>
                m.UserId == UserId && m.CompanyId == db.CurrentCompanyId && m.IsActive
                && (m.Role == "Technician" || m.Role == "CompanyAdmin"));
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await CanOperateAsync()) return Forbid();
        await LoadAsync(id);
        if (Ticket is null) return NotFound();
        Feedback = TempData["TicketMessageFeedback"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSendAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (!await CanOperateAsync()) return Forbid();

        Body = (Body ?? "").Trim();
        if (Body.Length is < 3 or > 4000)
        {
            TempData["TicketMessageFeedback"] = "متن پیام باید بین ۳ تا ۴۰۰۰ نویسه باشد.";
            return RedirectToPage(new { id });
        }

        var ticket = await db.ServiceRequests.FirstOrDefaultAsync(x => x.Id == id);
        if (ticket is null) return NotFound();

        var now = DateTime.UtcNow;
        db.ServiceRequestMessages.Add(new ServiceRequestMessage
        {
            ServiceRequestId = ticket.Id,
            AuthorUserId = UserId,
            Body = Body,
            IsInternal = IsInternal,
            CreatedAtUtc = now
        });

        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId,
            ActionKey = IsInternal ? "ticket.internal-note.added" : "ticket.public-reply.added",
            EntityType = "ServiceRequest",
            EntityId = ticket.TicketCode,
            Description = IsInternal ? "یادداشت داخلی برای درخواست ثبت شد." : "پاسخ قابل مشاهده برای درخواست‌کننده ثبت شد.",
            OccurredAt = now
        });

        if (!IsInternal && ticket.RequesterId != UserId)
        {
            db.Notifications.Add(new PortalNotification
            {
                UserId = ticket.RequesterId,
                Title = "پاسخ جدید برای درخواست IT",
                Message = $"برای درخواست {ticket.TicketCode} پاسخ جدید ثبت شده است.",
                Link = $"/Requests/Details?code={Uri.EscapeDataString(ticket.TicketCode)}",
                CreatedAt = now
            });
        }

        await db.SaveChangesAsync();
        TempData["TicketMessageFeedback"] = IsInternal
            ? "یادداشت داخلی ذخیره شد و برای درخواست‌کننده نمایش داده نمی‌شود."
            : "پاسخ برای درخواست‌کننده ارسال شد.";
        return RedirectToPage(new { id });
    }

    private async Task LoadAsync(int id)
    {
        Ticket = await db.ServiceRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (Ticket is null) return;

        var policy = await db.ServiceRequestSlaPolicies.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Priority == Ticket.Priority && x.IsEnabled);
        if (policy is not null)
        {
            var firstResponseAt = await db.ServiceRequestMessages.AsNoTracking()
                .Where(x => x.ServiceRequestId == id && !x.IsInternal && x.AuthorUserId != Ticket.RequesterId)
                .OrderBy(x => x.CreatedAtUtc)
                .Select(x => (DateTime?)x.CreatedAtUtc)
                .FirstOrDefaultAsync();

            Sla = ServiceRequestSlaEvaluator.Evaluate(Ticket, policy, firstResponseAt, DateTime.UtcNow);
        }

        RequesterName = await db.Users.AsNoTracking()
            .Where(x => x.Id == Ticket.RequesterId)
            .Select(x => x.DisplayName)
            .FirstOrDefaultAsync() ?? "کاربر";

        Messages = await (
            from message in db.ServiceRequestMessages.AsNoTracking()
            join author in db.Users.AsNoTracking() on message.AuthorUserId equals author.Id into authors
            from author in authors.DefaultIfEmpty()
            where message.ServiceRequestId == id
            orderby message.CreatedAtUtc
            select new MessageRow(
                message.Id,
                message.Body,
                message.IsInternal,
                message.CreatedAtUtc,
                author == null || string.IsNullOrWhiteSpace(author.DisplayName)
                    ? (author == null ? "کاربر" : author.UserName ?? "کاربر")
                    : author.DisplayName))
            .ToListAsync();
    }
}