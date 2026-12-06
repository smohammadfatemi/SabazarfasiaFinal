using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class TargetGroupsModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<GroupRow> Groups { get; private set; } = [];
    public sealed record GroupRow(int Id, string Name, string Description, int MatchingCustomers, DateTime UpdatedAtUtc);
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public string Status { get; set; } = "";
    [BindProperty] public bool DueOnly { get; set; }
    [BindProperty] public bool StaleOnly { get; set; }
    [BindProperty] public bool UpcomingOnly { get; set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private sealed record Criteria(int Version, string Status, bool DueOnly, bool StaleOnly, bool UpcomingOnly);

    private static bool IsValidCriteria([NotNullWhen(true)] Criteria? criteria)
    {
        if (criteria is null || criteria.Version != 1 || criteria.Status is null) return false;
        if (criteria.Status.Length > 0 &&
            (!Enum.TryParse<CrmCustomerStatus>(criteria.Status, true, out var status) || !Enum.IsDefined(status)))
            return false;
        return !(criteria.DueOnly && criteria.UpcomingOnly)
            && !(criteria.StaleOnly && (criteria.DueOnly || criteria.UpcomingOnly));
    }

    public async Task<IActionResult> OnGetAsync(int? editId = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var now = DateTime.UtcNow;
        var groups = await db.CrmTargetGroups.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var rows = new List<GroupRow>();
        foreach (var group in groups)
        {
            Criteria? criteria;
            try { criteria = JsonSerializer.Deserialize<Criteria>(group.CriteriaJson); }
            catch (JsonException) { continue; }
            if (!IsValidCriteria(criteria)) continue;
            var q = db.CrmCustomers.AsNoTracking();
            if (Enum.TryParse<CrmCustomerStatus>(criteria.Status, true, out var status) && Enum.IsDefined(status))
                q = q.Where(c => c.Status == status);
            if (criteria.DueOnly) q = q.Where(c => c.NextFollowUpAt != null && c.NextFollowUpAt <= now);
            if (criteria.UpcomingOnly) q = q.Where(c => c.NextFollowUpAt > now && c.NextFollowUpAt <= now.AddDays(7));
            if (criteria.StaleOnly) q = q.Where(c => !db.CrmActivities.Any(a => a.CustomerId == c.Id && a.OccurredAt >= now.AddDays(-30) && a.OccurredAt <= now));
            rows.Add(new GroupRow(group.Id, group.Name, group.Description, await q.CountAsync(), group.UpdatedAtUtc));
        }
        Groups = rows;
        if (editId is > 0)
        {
            var selected = await db.CrmTargetGroups.AsNoTracking().SingleOrDefaultAsync(x => x.Id == editId.Value);
            if (selected is not null)
            {
                try
                {
                    var criteria = JsonSerializer.Deserialize<Criteria>(selected.CriteriaJson);
                    if (IsValidCriteria(criteria))
                    {
                        EditId = selected.Id;
                        Name = selected.Name;
                        Description = selected.Description;
                        Status = criteria.Status;
                        DueOnly = criteria.DueOnly;
                        StaleOnly = criteria.StaleOnly;
                        UpcomingOnly = criteria.UpcomingOnly;
                    }
                }
                catch (JsonException) { }
            }
        }
        Notice = TempData["Notice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Name = (Name ?? "").Trim(); Description = (Description ?? "").Trim(); Status = (Status ?? "").Trim();
        if (Name.Length is < 2 or > 100 || Description.Length > 500 ||
            (Status.Length > 0 && (!Enum.TryParse<CrmCustomerStatus>(Status, true, out var parsed) || !Enum.IsDefined(parsed))) ||
            (DueOnly && UpcomingOnly) || (StaleOnly && (DueOnly || UpcomingOnly)))
        { Error = "نام یا معیارهای گروه معتبر نیستند؛ ترکیب فیلترهای زمانی را بررسی کنید."; await OnGetAsync(); return Page(); }
        var criteria = new Criteria(1, Status, DueOnly, StaleOnly, UpcomingOnly);
        var json = JsonSerializer.Serialize(criteria);
        if (json.Length > 2000) { Error = "معیارهای گروه بیش از حد طولانی هستند."; await OnGetAsync(); return Page(); }
        var now = DateTime.UtcNow;
        try
        {
            if (EditId is > 0)
            {
                var existing = await db.CrmTargetGroups.SingleOrDefaultAsync(x => x.Id == EditId.Value);
                if (existing is null) return NotFound();
                existing.Name = Name;
                existing.Description = Description;
                existing.CriteriaJson = json;
                existing.UpdatedAtUtc = now;
            }
            else
            {
                db.CrmTargetGroups.Add(new CrmTargetGroup { Name = Name, Description = Description, CriteriaJson = json, CreatedByUserId = UserId, CreatedAtUtc = now, UpdatedAtUtc = now });
            }
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException) { Error = "گروهی با این نام از قبل در شرکت ثبت شده است."; await OnGetAsync(EditId); return Page(); }
        TempData["Notice"] = EditId is > 0
            ? "گروه هدف ویرایش شد؛ اعضا همچنان به‌صورت پویا محاسبه می‌شوند."
            : "گروه هدف ذخیره شد؛ اعضا به‌صورت پویا از بانک مشتریان محاسبه می‌شوند.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetExportGroupAsync(int id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();

        var group = await db.CrmTargetGroups.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (group is null) return NotFound();

        Criteria? criteria;
        try { criteria = JsonSerializer.Deserialize<Criteria>(group.CriteriaJson); }
        catch (JsonException) { return BadRequest("معیارهای گروه قابل خواندن نیستند."); }
        if (!IsValidCriteria(criteria)) return BadRequest("معیارهای ذخیره‌شده گروه نامعتبر یا پشتیبانی‌نشده هستند.");

        var now = DateTime.UtcNow;
        var query = db.CrmCustomers.AsNoTracking();
        if (Enum.TryParse<CrmCustomerStatus>(criteria.Status, true, out var status) && Enum.IsDefined(status))
            query = query.Where(c => c.Status == status);
        if (criteria.DueOnly) query = query.Where(c => c.NextFollowUpAt != null && c.NextFollowUpAt <= now);
        if (criteria.UpcomingOnly) query = query.Where(c => c.NextFollowUpAt > now && c.NextFollowUpAt <= now.AddDays(7));
        if (criteria.StaleOnly) query = query.Where(c => !db.CrmActivities.Any(a => a.CustomerId == c.Id && a.OccurredAt >= now.AddDays(-30) && a.OccurredAt <= now));

        var matchingCustomers = await query.CountAsync(cancellationToken);
        if (matchingCustomers > 50000)
            return BadRequest("تعداد اعضای گروه بیش از سقف ۵۰٬۰۰۰ ردیف خروجی است؛ معیارهای گروه را محدودتر کنید تا فایل ناقص دریافت نکنید.");

        var customers = await query.OrderBy(c => c.Name)
            .Select(c => new { c.Name, c.Organization, c.Phone, c.Email, c.Status, c.NextFollowUpAt, c.Notes })
            .ToListAsync(cancellationToken);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("اعضای گروه");
        var headers = new[] { "نام مشتری", "شرکت", "شماره تماس", "ایمیل", "وضعیت", "موعد پیگیری", "یادداشت" };
        for (var column = 0; column < headers.Length; column++)
        {
            var cell = sheet.Cell(1, column + 1);
            cell.Value = headers[column];
        }
        for (var index = 0; index < customers.Count; index++)
        {
            var row = index + 2;
            var values = new[] { customers[index].Name, customers[index].Organization, customers[index].Phone, customers[index].Email, customers[index].Status.ToString(), customers[index].NextFollowUpAt?.ToString("yyyy-MM-dd HH:mm"), customers[index].Notes };
            for (var column = 0; column < values.Length; column++)
            {
                if (values[column] is null) continue;
                var cell = sheet.Cell(row, column + 1);
                cell.Value = values[column]!;
            }
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents(1, 60);
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        var safeName = string.Concat(group.Name.Where(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_')).Trim();
        if (string.IsNullOrWhiteSpace(safeName)) safeName = "TargetGroup";
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"CRM-TargetGroup-{safeName}-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var group = await db.CrmTargetGroups.SingleOrDefaultAsync(x => x.Id == id);
        if (group is null) return NotFound();
        db.CrmTargetGroups.Remove(group);
        await db.SaveChangesAsync();
        TempData["Notice"] = "گروه هدف حذف شد.";
        return RedirectToPage();
    }
}
