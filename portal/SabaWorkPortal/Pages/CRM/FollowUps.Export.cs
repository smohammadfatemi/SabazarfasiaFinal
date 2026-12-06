using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

public sealed partial class FollowUpsModel
{
    public async Task<IActionResult> OnGetExportAsync(string? bucket = "all", CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        bucket = bucket is "overdue" or "today" or "upcoming" or "unscheduled" ? bucket : "all";
        var now = DateTime.UtcNow;
        var customers = db.CrmCustomers.AsNoTracking().Where(x => x.Status != CrmCustomerStatus.Inactive);
        var query = from customer in customers
                    join owner in db.Users.AsNoTracking() on customer.OwnerUserId equals owner.Id into owners
                    from owner in owners.DefaultIfEmpty()
                    select new
                    {
                        customer.Name, customer.Organization, customer.Phone, customer.Email,
                        Owner = owner == null ? "کاربر نامشخص" :
                            (string.IsNullOrWhiteSpace(owner.DisplayName) ? (owner.UserName ?? "کاربر") : owner.DisplayName),
                        customer.NextFollowUpAt,
                        LastActivity = db.CrmActivities.Where(a => a.CustomerId == customer.Id)
                            .OrderByDescending(a => a.OccurredAt).Select(a => a.Summary).FirstOrDefault(),
                        LastActivityAt = db.CrmActivities.Where(a => a.CustomerId == customer.Id)
                            .OrderByDescending(a => a.OccurredAt).Select(a => (DateTime?)a.OccurredAt).FirstOrDefault()
                    };
        query = bucket switch
        {
            "overdue" => query.Where(x => x.NextFollowUpAt != null && x.NextFollowUpAt <= now),
            "today" => query.Where(x => x.NextFollowUpAt >= now.Date && x.NextFollowUpAt < now.Date.AddDays(1)),
            "upcoming" => query.Where(x => x.NextFollowUpAt > now && x.NextFollowUpAt <= now.AddDays(7)),
            "unscheduled" => query.Where(x => x.NextFollowUpAt == null),
            _ => query
        };
        var rows = await query.OrderBy(x => x.NextFollowUpAt == null).ThenBy(x => x.NextFollowUpAt)
            .Take(50001).ToListAsync(cancellationToken);
        if (rows.Count > 50000) return BadRequest("تعداد پیگیری‌ها بیش از سقف ۵۰٬۰۰۰ ردیف خروجی است.");
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("صف پیگیری");
        var headers = new[] { "مشتری", "سازمان", "تلفن", "ایمیل", "مسئول پیگیری", "موعد UTC", "آخرین فعالیت", "زمان آخرین فعالیت UTC" };
        for (var c = 0; c < headers.Length; c++) sheet.Cell(1, c + 1).Value = headers[c];
        for (var i = 0; i < rows.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var x = rows[i]; var r = i + 2;
            sheet.Cell(r, 1).Value = x.Name; sheet.Cell(r, 2).Value = x.Organization;
            sheet.Cell(r, 3).Value = x.Phone; sheet.Cell(r, 4).Value = x.Email;
            sheet.Cell(r, 5).Value = x.Owner;
            if (x.NextFollowUpAt.HasValue) sheet.Cell(r, 6).Value = x.NextFollowUpAt.Value;
            sheet.Cell(r, 7).Value = x.LastActivity;
            if (x.LastActivityAt.HasValue) sheet.Cell(r, 8).Value = x.LastActivityAt.Value;
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.SheetView.FreezeRows(1); sheet.RangeUsed()?.SetAutoFilter(); sheet.Columns().AdjustToContents(1, 55);
        using var output = new MemoryStream(); workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"CRM-FollowUps-{bucket}-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }
}
