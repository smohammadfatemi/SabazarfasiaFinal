using System.Data;
using System.Globalization;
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
    private readonly PortalDbContext _db = db;

    public List<CorrespondenceLetter> Letters { get; private set; } = [];
    public List<PortalUser> Colleagues { get; private set; } = [];
    public List<InboxItem> Inbox { get; private set; } = [];
    public List<RouteHistoryItem> RouteHistory { get; private set; } = [];
    public int RegistryId { get; private set; }
    public bool CanManage { get; private set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("شناسه کاربر واردشده معتبر نیست.");

    private async Task<string?> GetActiveRoleAsync()
    {
        if (_db.CurrentCompanyId is not int companyId || string.IsNullOrWhiteSpace(UserId)) return null;
        return await _db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    private static bool IsCorrespondenceManager(string? role) =>
        role is "CompanyAdmin" or "Secretariat" or "CorrespondenceAdmin";

    public async Task<IActionResult> OnGetAsync()
    {
        if (_db.CurrentCompanyId is not int companyId || companyId <= 0)
            return Forbid();

        var role = await GetActiveRoleAsync();
        if (role is null && !User.IsInRole("SuperAdmin")) return Forbid();
        CanManage = User.IsInRole("SuperAdmin") || IsCorrespondenceManager(role);

        var registry = await _db.CorrespondenceRegistries.OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (registry is null)
        {
            registry = new CorrespondenceRegistry
            {
                CompanyId = companyId,
                Name = "دبیرخانه مرکزی",
                Code = "MAIN",
                CurrentYear = new PersianCalendar().GetYear(DateTime.UtcNow),
                CreatedByUserId = UserId
            };
            _db.CorrespondenceRegistries.Add(registry);
            await _db.SaveChangesAsync();
        }

        RegistryId = registry.Id;
        var letterQuery = _db.CorrespondenceLetters.AsNoTracking().Where(x => x.RegistryId == RegistryId);
        if (!CanManage)
        {
            letterQuery = letterQuery.Where(x =>
                (x.Status == "Draft" && x.CreatedByUserId == UserId) ||
                (x.Status != "Draft" &&
                 ((x.Classification == null || (x.Classification != "محرمانه" && x.Classification != "خیلی محرمانه")) ||
                  x.CreatedByUserId == UserId ||
                  _db.CorrespondenceRoutes.Any(route => route.LetterId == x.Id && route.ToUserId == UserId))));
        }
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            letterQuery = letterQuery.Where(x =>
                (x.RegisterCode != null && x.RegisterCode.Contains(term)) || x.Subject.Contains(term) ||
                (x.SenderName != null && x.SenderName.Contains(term)) ||
                (x.RecipientName != null && x.RecipientName.Contains(term)) ||
                (x.SenderReferenceNumber != null && x.SenderReferenceNumber.Contains(term)));
        }
        Letters = await letterQuery.OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync();

        Inbox = await (from route in _db.CorrespondenceRoutes.AsNoTracking()
                       join letter in _db.CorrespondenceLetters.AsNoTracking()
                         on new { route.CompanyId, Id = route.LetterId } equals new { letter.CompanyId, Id = letter.Id }
                       where route.ToUserId == UserId && route.ActionedAtUtc == null
                       orderby route.DueAtUtc, route.RoutedAtUtc descending
                       select new InboxItem
                       {
                           RouteId = route.Id, LetterId = letter.Id, RegisterCode = letter.RegisterCode,
                           Subject = letter.Subject, Note = route.Note, DueAtUtc = route.DueAtUtc,
                           RoutedAtUtc = route.RoutedAtUtc
                       }).ToListAsync();

        var routeQuery = from route in _db.CorrespondenceRoutes.AsNoTracking()
                         join letter in _db.CorrespondenceLetters.AsNoTracking()
                           on new { route.CompanyId, Id = route.LetterId } equals new { letter.CompanyId, Id = letter.Id }
                         join fromUser in _db.Users.AsNoTracking() on route.FromUserId equals fromUser.Id
                         join toUser in _db.Users.AsNoTracking() on route.ToUserId equals toUser.Id
                         where route.CompanyId == companyId &&
                               (CanManage || route.FromUserId == UserId || route.ToUserId == UserId)
                         orderby route.RoutedAtUtc descending
                         select new RouteHistoryItem
                         {
                             LetterId = route.LetterId, RegisterCode = letter.RegisterCode,
                             Subject = letter.Subject, FromName = fromUser.DisplayName,
                             ToName = toUser.DisplayName, Note = route.Note,
                             RoutedAtUtc = route.RoutedAtUtc, DueAtUtc = route.DueAtUtc,
                             ActionedAtUtc = route.ActionedAtUtc, ActionNote = route.ActionNote
                         };
        RouteHistory = await routeQuery.Take(200).ToListAsync();

        if (CanManage) Colleagues = await (from membership in _db.CompanyMemberships.AsNoTracking()
                            join user in _db.Users.AsNoTracking() on membership.UserId equals user.Id
                            where membership.CompanyId == companyId && membership.IsActive
                            orderby user.DisplayName
                            select user).ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateDraftAsync(string direction, string subject,
        string? senderName, string? senderOrganization, string? senderReferenceNumber,
        DateTime? senderLetterDate, string? recipientName, string? recipientOrganization,
        string? classification)
    {
        if (_db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var role = await GetActiveRoleAsync();
        if (role is null && !User.IsInRole("SuperAdmin")) return Forbid();
        direction = direction == "Outgoing" ? "Outgoing" : "Incoming";
        subject = (subject ?? "").Trim();
        if (subject.Length is < 2 or > 300)
        {
            TempData["Error"] = "موضوع نامه باید بین ۲ تا ۳۰۰ نویسه باشد.";
            return RedirectToPage();
        }

        var registry = await _db.CorrespondenceRegistries.OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (registry is null)
        {
            registry = new CorrespondenceRegistry { CompanyId = companyId, Name = "دبیرخانه مرکزی", Code = "MAIN", CurrentYear = new PersianCalendar().GetYear(DateTime.UtcNow), CreatedByUserId = UserId };
            _db.CorrespondenceRegistries.Add(registry);
            await _db.SaveChangesAsync();
        }

        _db.CorrespondenceLetters.Add(new CorrespondenceLetter
        {
            CompanyId = companyId, RegistryId = registry.Id, Direction = direction, Status = "Draft",
            Subject = subject, SenderName = Clean(senderName, 200), SenderOrganization = Clean(senderOrganization, 200),
            SenderReferenceNumber = Clean(senderReferenceNumber, 80), SenderLetterDate = senderLetterDate,
            RecipientName = Clean(recipientName, 200), RecipientOrganization = Clean(recipientOrganization, 200),
            Classification = Clean(classification, 40), CreatedByUserId = UserId
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "پیش‌نویس نامه ثبت شد. شماره دبیرخانه هنگام ثبت نهایی اختصاص می‌یابد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRegisterAsync(long id)
    {
        if (_db.CurrentCompanyId is null) return Forbid();
        var role = await GetActiveRoleAsync();
        if (!User.IsInRole("SuperAdmin") && !IsCorrespondenceManager(role)) return Forbid();
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var letter = await _db.CorrespondenceLetters.SingleOrDefaultAsync(x => x.Id == id);
        if (letter is null) return NotFound();
        if (letter.Status != "Draft")
        {
            TempData["Error"] = "فقط پیش‌نویس قابل ثبت نهایی است.";
            return RedirectToPage();
        }

        var registry = await _db.CorrespondenceRegistries.SingleAsync(x => x.Id == letter.RegistryId);
        var year = new PersianCalendar().GetYear(DateTime.UtcNow);
        if (registry.CurrentYear != year)
        {
            registry.CurrentYear = year;
            registry.LastIncomingNumber = 0;
            registry.LastOutgoingNumber = 0;
        }

        var number = letter.Direction == "Incoming"
            ? ++registry.LastIncomingNumber
            : ++registry.LastOutgoingNumber;
        letter.RegisterYear = year;
        letter.RegisterNumber = number;
        letter.RegisterCode = $"{(letter.Direction == "Incoming" ? "IN" : "OUT")}/{year}/{number:D5}";
        letter.Status = "Registered";
        letter.RegisteredByUserId = UserId;
        letter.RegisteredAtUtc = DateTime.UtcNow;
        letter.UpdatedAtUtc = DateTime.UtcNow;
        _db.ActivityLogs.Add(new PortalActivityLog { CompanyId = _db.CurrentCompanyId!.Value, UserId = UserId, ActionKey = "correspondence.register", EntityType = "CorrespondenceLetter", EntityId = letter.Id.ToString(), Description = $"ثبت نهایی نامه {letter.RegisterCode}" });
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = $"نامه با شماره {letter.RegisterCode} در دبیرخانه ثبت نهایی شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRouteAsync(long id, string toUserId, string? note, DateTime? dueAtUtc)
    {
        if (_db.CurrentCompanyId is not int companyId) return Forbid();
        var role = await GetActiveRoleAsync();
        if (!User.IsInRole("SuperAdmin") && !IsCorrespondenceManager(role)) return Forbid();
        var letter = await _db.CorrespondenceLetters.SingleOrDefaultAsync(x => x.Id == id);
        if (letter is null) return NotFound();
        if (letter.Status is not ("Registered" or "Closed"))
        {
            TempData["Error"] = "برای ارجاع، ابتدا نامه را ثبت نهایی کنید.";
            return RedirectToPage();
        }

        var isMember = await _db.CompanyMemberships.AnyAsync(x => x.CompanyId == companyId && x.UserId == toUserId && x.IsActive);
        if (!isMember)
        {
            TempData["Error"] = "گیرنده انتخاب‌شده عضو فعال این شرکت نیست.";
            return RedirectToPage();
        }

        _db.CorrespondenceRoutes.Add(new CorrespondenceRoute
        {
            CompanyId = companyId, LetterId = id, FromUserId = UserId, ToUserId = toUserId,
            Note = Clean(note, 2000), DueAtUtc = dueAtUtc
        });
        letter.Status = "Registered";
        letter.UpdatedAtUtc = DateTime.UtcNow;
        _db.ActivityLogs.Add(new PortalActivityLog { CompanyId = companyId, UserId = UserId, ActionKey = "correspondence.route", EntityType = "CorrespondenceLetter", EntityId = letter.Id.ToString(), Description = $"ارجاع نامه {letter.RegisterCode} به کاربر {toUserId}" });
        await _db.SaveChangesAsync();
        TempData["Success"] = "نامه به کارتابل همکار ارجاع شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCompleteRouteAsync(long routeId, string? actionNote)
    {
        if (_db.CurrentCompanyId is null) return Forbid();
        var route = await _db.CorrespondenceRoutes.SingleOrDefaultAsync(x => x.Id == routeId && x.ToUserId == UserId);
        if (route is null) return NotFound();
        if (route.ActionedAtUtc is null)
        {
            route.ActionedAtUtc = DateTime.UtcNow;
            route.ActionNote = Clean(actionNote, 2000);
            _db.ActivityLogs.Add(new PortalActivityLog
            {
                CompanyId = _db.CurrentCompanyId.Value, UserId = UserId,
                ActionKey = "correspondence.actioned", EntityType = "CorrespondenceRoute",
                EntityId = route.Id.ToString(), Description = "اقدام روی ارجاع نامه ثبت شد."
            });
            await _db.SaveChangesAsync();
        }
        TempData["Success"] = "اقدام شما در کارتابل ثبت شد.";
        return RedirectToPage();
    }

    public sealed class RouteHistoryItem
    {
        public long LetterId { get; set; }
        public string? RegisterCode { get; set; }
        public string Subject { get; set; } = "";
        public string FromName { get; set; } = "";
        public string ToName { get; set; } = "";
        public string? Note { get; set; }
        public DateTime RoutedAtUtc { get; set; }
        public DateTime? DueAtUtc { get; set; }
        public DateTime? ActionedAtUtc { get; set; }
        public string? ActionNote { get; set; }
    }

    public sealed class InboxItem
    {
        public long RouteId { get; set; }
        public long LetterId { get; set; }
        public string? RegisterCode { get; set; }
        public string Subject { get; set; } = "";
        public string? Note { get; set; }
        public DateTime? DueAtUtc { get; set; }
        public DateTime RoutedAtUtc { get; set; }
    }

    private static string? Clean(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, max)];
}