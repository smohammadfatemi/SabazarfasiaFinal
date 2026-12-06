using System.Security.Claims;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Technician;

[Authorize]
public class ReportsModel(PortalDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    [BindProperty(SupportsGet = true)] public TicketStatus? Status { get; set; }
    [BindProperty(SupportsGet = true)] public TicketPriority? Priority { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    public int TotalCount { get; private set; }
    public int OpenCount { get; private set; }
    public int UnassignedCount { get; private set; }
    public int ResolvedCount { get; private set; }
    public double? AverageResolutionHours { get; private set; }
    public int FirstResponseCount { get; private set; }
    public double? AverageFirstResponseHours { get; private set; }
    public DateTime GeneratedAtUtc { get; private set; }

    private async Task<bool> CanOperateAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return false;
        return User.IsInRole("SuperAdmin") ||
            await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking().AnyAsync(m =>
                m.UserId == userId && m.CompanyId == companyId && m.IsActive &&
                (m.Role == "Technician" || m.Role == "CompanyAdmin"));
    }

    private async Task<List<ServiceRequest>> LoadRequestsAsync()
    {
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return [];
        var query = db.ServiceRequests.AsNoTracking().Where(t => t.CompanyId == companyId.Value);
        if (From.HasValue) query = query.Where(t => t.CreatedAt >= From.Value.Date);
        if (To.HasValue) query = query.Where(t => t.CreatedAt < To.Value.Date.AddDays(1));
        if (Status.HasValue && Enum.IsDefined(Status.Value)) query = query.Where(t => t.Status == Status.Value);
        if (Priority.HasValue && Enum.IsDefined(Priority.Value)) query = query.Where(t => t.Priority == Priority.Value);
        return await query.OrderByDescending(t => t.CreatedAt).Take(10000).ToListAsync();
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanOperateAsync()) return Forbid();
        var requests = await LoadRequestsAsync();
        var userIds = requests.SelectMany(t => new[] { t.RequesterId, t.AssignedTechnicianId })
            .Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        var names = await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            requests = requests.Where(t =>
                t.TicketCode.Contains(term) || t.Subject.Contains(term) ||
                t.Department.Contains(term) ||
                (names.TryGetValue(t.RequesterId, out var requester) && requester.Contains(term)) ||
                (!string.IsNullOrWhiteSpace(t.AssignedTechnicianId) &&
                 names.TryGetValue(t.AssignedTechnicianId, out var technician) && technician.Contains(term)))
                .ToList();
        }
        SetSummary(requests);
        var ticketCodes = requests.Select(t => t.TicketCode).Distinct().ToList();
        if (ticketCodes.Count > 0)
        {
            var firstResponses = await db.ActivityLogs.AsNoTracking()
                .Where(a => a.EntityType == "ServiceRequest"
                    && a.ActionKey == "ticket.technician.response"
                    && a.EntityId != null && ticketCodes.Contains(a.EntityId))
                .GroupBy(a => a.EntityId!)
                .Select(g => new { TicketCode = g.Key, At = g.Min(a => a.OccurredAt) })
                .ToDictionaryAsync(x => x.TicketCode, x => x.At);
            var responseHours = requests
                .Where(t => firstResponses.TryGetValue(t.TicketCode, out var at) && at >= t.CreatedAt)
                .Select(t => (firstResponses[t.TicketCode] - t.CreatedAt).TotalHours)
                .ToList();
            FirstResponseCount = responseHours.Count;
            AverageFirstResponseHours = responseHours.Count == 0 ? null : responseHours.Average();
        }
        return Page();
    }

    public async Task<IActionResult> OnGetExportAsync()
    {
        if (!await CanOperateAsync()) return Forbid();
        var requests = await LoadRequestsAsync();
        var userIds = requests.SelectMany(t => new[] { t.RequesterId, t.AssignedTechnicianId })
            .Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        var names = await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            requests = requests.Where(t =>
                t.TicketCode.Contains(term) || t.Subject.Contains(term) ||
                t.Department.Contains(term) ||
                (names.TryGetValue(t.RequesterId, out var requester) && requester.Contains(term)) ||
                (!string.IsNullOrWhiteSpace(t.AssignedTechnicianId) &&
                 names.TryGetValue(t.AssignedTechnicianId, out var technician) && technician.Contains(term)))
                .ToList();
        }

        var ticketCodes = requests.Select(t => t.TicketCode).Distinct().ToList();
        var firstResponses = ticketCodes.Count == 0
            ? new Dictionary<string, DateTime>()
            : await db.ActivityLogs.AsNoTracking()
                .Where(a => a.EntityType == "ServiceRequest"
                    && a.ActionKey == "ticket.technician.response"
                    && a.EntityId != null && ticketCodes.Contains(a.EntityId))
                .GroupBy(a => a.EntityId!)
                .Select(g => new { TicketCode = g.Key, At = g.Min(a => a.OccurredAt) })
                .ToDictionaryAsync(x => x.TicketCode, x => x.At);
        var responseHours = requests
            .Where(t => firstResponses.ContainsKey(t.TicketCode) && firstResponses[t.TicketCode] >= t.CreatedAt)
            .Select(t => (firstResponses[t.TicketCode] - t.CreatedAt).TotalHours)
            .ToList();

        using var workbook = new XLWorkbook();
        var detail = workbook.Worksheets.Add("جزئیات درخواست‌ها");
        var headers = new[] { "کد درخواست", "موضوع", "درخواست‌کننده", "واحد", "کارشناس مسئول", "اولویت", "وضعیت", "تاریخ ثبت (UTC)", "تاریخ بسته‌شدن (UTC)", "زمان حل (ساعت)", "سن درخواست (روز)", "اولین پاسخ کارشناس (UTC)", "زمان اولین پاسخ (ساعت)" };
        for (var i = 0; i < headers.Length; i++) detail.Cell(1, i + 1).Value = headers[i];
        var now = DateTime.UtcNow;
        for (var i = 0; i < requests.Count; i++)
        {
            var t = requests[i];
            var row = i + 2;
            detail.Cell(row, 1).Value = t.TicketCode;
            detail.Cell(row, 2).Value = t.Subject;
            detail.Cell(row, 3).Value = names.GetValueOrDefault(t.RequesterId, "کاربر نامشخص");
            detail.Cell(row, 4).Value = t.Department;
            detail.Cell(row, 5).Value = string.IsNullOrWhiteSpace(t.AssignedTechnicianId) ? "تخصیص‌نیافته" : names.GetValueOrDefault(t.AssignedTechnicianId, "کارشناس نامشخص");
            detail.Cell(row, 6).Value = t.Priority.ToString();
            detail.Cell(row, 7).Value = t.Status.ToString().Replace('_', ' ');
            detail.Cell(row, 8).Value = t.CreatedAt;
            if (t.ClosedAt.HasValue) detail.Cell(row, 9).Value = t.ClosedAt.Value;
            if (t.ClosedAt.HasValue && t.ClosedAt.Value >= t.CreatedAt)
                detail.Cell(row, 10).Value = Math.Round((t.ClosedAt.Value - t.CreatedAt).TotalHours, 2);
            detail.Cell(row, 11).Value = Math.Max(0, (int)(now - t.CreatedAt).TotalDays);
            if (firstResponses.TryGetValue(t.TicketCode, out var firstResponseAt))
            {
                detail.Cell(row, 12).Value = firstResponseAt;
                if (firstResponseAt >= t.CreatedAt)
                    detail.Cell(row, 13).Value = Math.Round((firstResponseAt - t.CreatedAt).TotalHours, 2);
            }
        }
        detail.Row(1).Style.Font.Bold = true;
        detail.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE4D6");
        detail.SheetView.FreezeRows(1);
        detail.RangeUsed()?.SetAutoFilter();
        detail.Columns().AdjustToContents();

        var performance = workbook.Worksheets.Add("عملکرد کارشناسان");
        var perfHeaders = new[] { "کارشناس", "کل درخواست‌های ارجاع‌شده", "باز", "حل‌شده یا بسته", "میانگین زمان حل (ساعت)" };
        for (var i = 0; i < perfHeaders.Length; i++) performance.Cell(1, i + 1).Value = perfHeaders[i];
        var groups = requests.Where(t => !string.IsNullOrWhiteSpace(t.AssignedTechnicianId))
            .GroupBy(t => t.AssignedTechnicianId!);
        var perfRow = 2;
        foreach (var group in groups.OrderBy(g => names.GetValueOrDefault(g.Key, g.Key)))
        {
            var closed = group.Where(t => (t.Status == TicketStatus.حل_شده || t.Status == TicketStatus.بسته) &&
                                          t.ClosedAt.HasValue && t.ClosedAt.Value >= t.CreatedAt).ToList();
            performance.Cell(perfRow, 1).Value = names.GetValueOrDefault(group.Key, "کارشناس نامشخص");
            performance.Cell(perfRow, 2).Value = group.Count();
            performance.Cell(perfRow, 3).Value = group.Count(t => t.Status != TicketStatus.حل_شده && t.Status != TicketStatus.بسته);
            performance.Cell(perfRow, 4).Value = group.Count(t => t.Status == TicketStatus.حل_شده || t.Status == TicketStatus.بسته);
            if (closed.Count > 0)
                performance.Cell(perfRow, 5).Value = Math.Round(closed.Average(t => (t.ClosedAt!.Value - t.CreatedAt).TotalHours), 2);
            perfRow++;
        }
        performance.Row(1).Style.Font.Bold = true;
        performance.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE4D6");
        performance.SheetView.FreezeRows(1);
        performance.RangeUsed()?.SetAutoFilter();
        performance.Columns().AdjustToContents();

        var summary = workbook.Worksheets.Add("خلاصه");
        summary.Cell(1, 1).Value = "گزارش میز خدمت فناوری اطلاعات";
        summary.Cell(2, 1).Value = "تعداد کل درخواست‌ها";
        summary.Cell(2, 2).Value = requests.Count;
        summary.Cell(3, 1).Value = "درخواست‌های باز";
        summary.Cell(3, 2).Value = requests.Count(t => t.Status != TicketStatus.حل_شده && t.Status != TicketStatus.بسته);
        summary.Cell(4, 1).Value = "درخواست‌های بدون مسئول";
        summary.Cell(4, 2).Value = requests.Count(t => string.IsNullOrWhiteSpace(t.AssignedTechnicianId));
        summary.Cell(5, 1).Value = "حل‌شده یا بسته";
        summary.Cell(5, 2).Value = requests.Count(t => t.Status == TicketStatus.حل_شده || t.Status == TicketStatus.بسته);
        var resolved = requests.Where(t => (t.Status == TicketStatus.حل_شده || t.Status == TicketStatus.بسته) &&
                                           t.ClosedAt.HasValue && t.ClosedAt.Value >= t.CreatedAt).ToList();
        summary.Cell(6, 1).Value = "میانگین زمان حل (ساعت)";
        if (resolved.Count > 0) summary.Cell(6, 2).Value = Math.Round(resolved.Average(t => (t.ClosedAt!.Value - t.CreatedAt).TotalHours), 2);
        summary.Cell(7, 1).Value = "درخواست‌های دارای پاسخ ثبت‌شده";
        summary.Cell(7, 2).Value = firstResponses.Count;
        summary.Cell(8, 1).Value = "میانگین زمان اولین پاسخ (ساعت)";
        if (responseHours.Count > 0)
            summary.Cell(8, 2).Value = Math.Round(responseHours.Average(), 2);
        summary.Cell(9, 1).Value = "زمان تهیه گزارش (UTC)";
        summary.Cell(9, 2).Value = DateTime.UtcNow;
        summary.Cell(11, 1).Value = "محدودیت گزارش";
        summary.Cell(11, 2).Value = "حداکثر ۱۰٬۰۰۰ درخواست در هر خروجی؛ فقط پاسخ‌های صریح ثبت‌شده توسط کارشناس در محاسبه اولین پاسخ لحاظ می‌شوند. درخواست‌های قدیمی‌تر از فعال‌شدن این قابلیت ممکن است پاسخ ثبت‌شده نداشته باشند.";
        summary.Columns().AdjustToContents();
        summary.Column(2).Width = Math.Max(28, summary.Column(2).Width);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var filename = $"Saba-ITSM-Report-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx";
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", filename);
    }

    private void SetSummary(List<ServiceRequest> requests)
    {
        TotalCount = requests.Count;
        OpenCount = requests.Count(t => t.Status != TicketStatus.حل_شده && t.Status != TicketStatus.بسته);
        UnassignedCount = requests.Count(t => string.IsNullOrWhiteSpace(t.AssignedTechnicianId));
        var resolved = requests.Where(t => (t.Status == TicketStatus.حل_شده || t.Status == TicketStatus.بسته) &&
                                           t.ClosedAt.HasValue && t.ClosedAt.Value >= t.CreatedAt).ToList();
        ResolvedCount = resolved.Count;
        AverageResolutionHours = resolved.Count == 0 ? null :
            resolved.Average(t => (t.ClosedAt!.Value - t.CreatedAt).TotalHours);
    }
}
