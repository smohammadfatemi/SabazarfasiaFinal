using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Pages.CRM;

public sealed partial class CampaignsModel
{
    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var rows = await (from campaign in db.CrmCampaigns.AsNoTracking()
                          join targetGroup in db.CrmTargetGroups.AsNoTracking()
                              on new { campaign.CompanyId, campaign.TargetGroupId }
                              equals new { targetGroup.CompanyId, TargetGroupId = targetGroup.Id }
                          orderby campaign.UpdatedAtUtc descending
                          select new
                          {
                              campaign.Name, TargetGroup = targetGroup.Name, Channel = campaign.Channel.ToString(),
                              Status = campaign.Status.ToString(), campaign.Subject, campaign.Objective,
                              campaign.Message, campaign.Budget, campaign.CurrencyCode,
                              campaign.ScheduledAtUtc, campaign.CreatedAtUtc, campaign.UpdatedAtUtc
                          }).Take(50001).ToListAsync(cancellationToken);
        if (rows.Count > 50000) return BadRequest("تعداد کمپین‌ها بیش از سقف ۵۰٬۰۰۰ ردیف خروجی است.");
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("کمپین‌ها");
        var headers = new[] { "نام کمپین", "گروه هدف", "کانال", "وضعیت", "موضوع", "هدف", "متن پیشنهادی", "بودجه", "ارز", "زمان برنامه‌ریزی", "تاریخ ایجاد UTC", "آخرین بروزرسانی UTC" };
        for (var c = 0; c < headers.Length; c++) sheet.Cell(1, c + 1).Value = headers[c];
        for (var i = 0; i < rows.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var x = rows[i]; var r = i + 2;
            sheet.Cell(r, 1).Value = x.Name; sheet.Cell(r, 2).Value = x.TargetGroup;
            sheet.Cell(r, 3).Value = x.Channel; sheet.Cell(r, 4).Value = x.Status;
            sheet.Cell(r, 5).Value = x.Subject; sheet.Cell(r, 6).Value = x.Objective; sheet.Cell(r, 7).Value = x.Message;
            if (x.Budget.HasValue) sheet.Cell(r, 8).Value = x.Budget.Value;
            sheet.Cell(r, 9).Value = x.CurrencyCode;
            if (x.ScheduledAtUtc.HasValue) sheet.Cell(r, 10).Value = x.ScheduledAtUtc.Value;
            sheet.Cell(r, 11).Value = x.CreatedAtUtc; sheet.Cell(r, 12).Value = x.UpdatedAtUtc;
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.SheetView.FreezeRows(1); sheet.RangeUsed()?.SetAutoFilter(); sheet.Columns().AdjustToContents(1, 55);
        using var output = new MemoryStream(); workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"CRM-Campaigns-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }
}
