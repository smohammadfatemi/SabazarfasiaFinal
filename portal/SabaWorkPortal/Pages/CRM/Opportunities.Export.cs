using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Pages.CRM;

public sealed partial class OpportunitiesModel
{
    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        var rows = await (from opportunity in db.CrmOpportunities.AsNoTracking()
                          join customer in db.CrmCustomers.AsNoTracking()
                              on new { opportunity.CompanyId, opportunity.CustomerId }
                              equals new { customer.CompanyId, CustomerId = customer.Id }
                          join owner in db.Users.AsNoTracking()
                              on opportunity.OwnerUserId equals owner.Id into owners
                          from owner in owners.DefaultIfEmpty()
                          orderby opportunity.UpdatedAtUtc descending
                          select new
                          {
                              opportunity.Title, Customer = customer.Name, Organization = customer.Organization,
                              opportunity.Amount, opportunity.CurrencyCode, opportunity.ProbabilityPercent,
                              Stage = opportunity.Stage.ToString(), opportunity.ExpectedCloseAtUtc,
                              Owner = owner == null ? "" : (owner.DisplayName ?? owner.UserName ?? ""),
                              opportunity.Source, opportunity.Competitor, opportunity.LossReason,
                              opportunity.UpdatedAtUtc
                          }).Take(50001).ToListAsync(cancellationToken);
        if (rows.Count > 50000) return BadRequest("تعداد فرصت‌ها بیش از سقف ۵۰٬۰۰۰ ردیف خروجی است؛ ابتدا فیلترها را محدود کنید.");
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("فرصت‌های فروش");
        var headers = new[] { "عنوان فرصت", "مشتری", "شرکت", "مبلغ", "ارز", "احتمال موفقیت٪", "مرحله", "تاریخ پیش‌بینی", "مسئول", "منبع", "رقیب", "دلیل باخت", "آخرین بروزرسانی UTC" };
        for (var c = 0; c < headers.Length; c++) sheet.Cell(1, c + 1).Value = headers[c];
        for (var i = 0; i < rows.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var x = rows[i]; var r = i + 2;
            sheet.Cell(r, 1).Value = x.Title; sheet.Cell(r, 2).Value = x.Customer; sheet.Cell(r, 3).Value = x.Organization;
            if (x.Amount.HasValue) sheet.Cell(r, 4).Value = x.Amount.Value;
            sheet.Cell(r, 5).Value = x.CurrencyCode; sheet.Cell(r, 6).Value = x.ProbabilityPercent;
            sheet.Cell(r, 7).Value = x.Stage;
            if (x.ExpectedCloseAtUtc.HasValue) sheet.Cell(r, 8).Value = x.ExpectedCloseAtUtc.Value;
            sheet.Cell(r, 9).Value = x.Owner; sheet.Cell(r, 10).Value = x.Source; sheet.Cell(r, 11).Value = x.Competitor;
            sheet.Cell(r, 12).Value = x.LossReason; sheet.Cell(r, 13).Value = x.UpdatedAtUtc;
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.SheetView.FreezeRows(1); sheet.RangeUsed()?.SetAutoFilter(); sheet.Columns().AdjustToContents(1, 55);
        using var output = new MemoryStream(); workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"CRM-Opportunities-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }
}
