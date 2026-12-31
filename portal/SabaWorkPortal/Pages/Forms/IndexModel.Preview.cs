using System.Net;
using System.Text;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Forms;

public sealed partial class IndexModel
{
    public async Task<IActionResult> OnGetPreviewAsync(int id, CancellationToken ct)
    {
        await LoadAsync(ct);
        if (CompanyId is not int companyId) return Forbid();

        var doc = await db.ControlledDocuments.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == id && x.CompanyId == companyId, ct);
        if (doc is null || (!CanControl && !(doc.Status == "Approved" && doc.IsCurrent) && !IsPublicReference(doc)))
            return NotFound();

        var path = Path.Combine(PortalPersistentStorage.Root, "ControlledDocuments", companyId.ToString(), doc.StoredFileName);
        if (!System.IO.File.Exists(path)) return NotFound();

        var extension = Path.GetExtension(doc.OriginalFileName).ToLowerInvariant();
        if (extension == ".pdf")
            return new PhysicalFileResult(path, "application/pdf") { EnableRangeProcessing = true };

        if (extension == ".docx")
        {
            // Prefer a paired PDF: it preserves the original Word layout, diagrams and page design.
            var pairedPdfName = Path.ChangeExtension(doc.OriginalFileName, ".pdf");
            var pairedPdf = await db.ControlledDocuments.AsNoTracking().FirstOrDefaultAsync(x =>
                x.CompanyId == companyId && x.OriginalFileName == pairedPdfName &&
                (CanControl || (x.Status == "Approved" && x.IsCurrent) || IsPublicReference(x)), ct);
            if (pairedPdf is not null)
            {
                var pairedPath = Path.Combine(PortalPersistentStorage.Root, "ControlledDocuments", companyId.ToString(), pairedPdf.StoredFileName);
                if (System.IO.File.Exists(pairedPath))
                    return new PhysicalFileResult(pairedPath, "application/pdf") { EnableRangeProcessing = true };
            }
        }

        var body = new StringBuilder();
        var title = WebUtility.HtmlEncode(doc.Title);

        if (extension == ".docx")
        {
            using var word = WordprocessingDocument.Open(path, false);
            var documentBody = word.MainDocumentPart?.Document?.Body;
            if (documentBody is null)
            {
                body.Append("<p>محتوای قابل نمایش در این سند پیدا نشد.</p>");
            }
            else
            {
                foreach (var element in documentBody.ChildElements)
                {
                    if (element is Paragraph paragraph)
                    {
                        var text = paragraph.InnerText.Trim();
                        if (!string.IsNullOrWhiteSpace(text))
                            body.Append("<p>").Append(WebUtility.HtmlEncode(text)).Append("</p>");
                    }
                    else if (element is Table table)
                    {
                        body.Append("<div class='table-wrap'><table class='word-table'>");
                        foreach (var row in table.Elements<TableRow>())
                        {
                            body.Append("<tr>");
                            foreach (var cell in row.Elements<TableCell>())
                                body.Append("<td>").Append(WebUtility.HtmlEncode(cell.InnerText.Trim())).Append("</td>");
                            body.Append("</tr>");
                        }
                        body.Append("</table></div>");
                    }
                }
                if (body.Length == 0)
                    body.Append("<p>متن قابل نمایش در این سند پیدا نشد. در صورت وجود نسخه PDF، پیش‌نمایش آن در دسترس خواهد بود.</p>");
            }
        }
        else if (extension == ".xlsx")
        {
            using var workbook = new XLWorkbook(path);
            foreach (var sheet in workbook.Worksheets)
            {
                var used = sheet.RangeUsed();
                body.Append("<section class='sheet-preview'>");
                body.Append("<div class='sheet-name'>").Append(WebUtility.HtmlEncode(sheet.Name)).Append("</div>");
                if (used is null)
                {
                    body.Append("<p>این کاربرگ هنوز محتوایی ندارد.</p></section>");
                    continue;
                }

                var firstRow = used.RangeAddress.FirstAddress.RowNumber;
                var lastRow = Math.Min(used.RangeAddress.LastAddress.RowNumber, 100);
                var firstColumn = used.RangeAddress.FirstAddress.ColumnNumber;
                var lastColumn = Math.Min(used.RangeAddress.LastAddress.ColumnNumber, 18);
                var columnCount = Math.Max(1, lastColumn - firstColumn + 1);

                body.Append("<div class='table-wrap'><table><thead><tr>");
                for (var column = firstColumn; column <= lastColumn; column++)
                    body.Append("<th>").Append(WebUtility.HtmlEncode(sheet.Cell(firstRow, column).GetFormattedString())).Append("</th>");
                body.Append("</tr></thead><tbody>");

                var hasData = false;
                for (var row = firstRow + 1; row <= lastRow; row++)
                {
                    var values = new List<string>(columnCount);
                    var rowHasValue = false;
                    for (var column = firstColumn; column <= lastColumn; column++)
                    {
                        var value = sheet.Cell(row, column).GetFormattedString();
                        values.Add(value);
                        if (!string.IsNullOrWhiteSpace(value)) rowHasValue = true;
                    }
                    if (!rowHasValue) continue;
                    hasData = true;
                    body.Append("<tr>");
                    foreach (var value in values)
                        body.Append("<td>").Append(WebUtility.HtmlEncode(value)).Append("</td>");
                    body.Append("</tr>");
                }

                if (!hasData)
                    body.Append("<tr><td class='empty-sheet' colspan='").Append(columnCount).Append("'>این کاربرگ هنوز داده‌ای ندارد.</td></tr>");
                body.Append("</tbody></table></div></section>");

                if (used.RangeAddress.LastAddress.RowNumber > 100)
                    body.Append("<p class='note'>برای کوتاه‌ماندن پیش‌نمایش، فقط ۱۰۰ ردیف نخست این کاربرگ نمایش داده شده است.</p>");
            }
        }
        else
        {
            body.Append("<div class='notice'><h2>پیش‌نمایش این قالب در مرورگر پشتیبانی نمی‌شود.</h2><p>برای مشاهده کامل، فایل را دریافت و با نرم‌افزار مربوط باز کنید.</p><a href='/Forms?handler=Download&id=")
                .Append(id)
                .Append("'>دریافت فایل</a></div>");
        }

        var html = $@"<!doctype html>
<html lang='fa' dir='rtl'>
<head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>
<title>{title}</title>
<style>
@font-face{{font-family:'YekanBakhOrash';src:url('/fonts/orash/Yekan-Bakh-FaNum-04-Regular.woff') format('woff');font-weight:400}}@font-face{{font-family:'YekanBakhOrash';src:url('/fonts/orash/Yekan-Bakh-FaNum-06-Bold.woff') format('woff');font-weight:600}}@font-face{{font-family:'YekanBakhOrash';src:url('/fonts/orash/Yekan-Bakh-FaNum-07-Heavy.woff') format('woff');font-weight:700}}*{{box-sizing:border-box}}body{{margin:0;padding:24px;background:#f7f7f7;color:#242424;font-family:'YekanBakhOrash',Arial,sans-serif;line-height:2}}
main{{max-width:1000px;margin:0 auto;background:#fff;border:1px solid #eee5e8;border-radius:14px;padding:26px;box-shadow:0 8px 26px #24161c0a}}
h1{{font-size:20px;margin:0 0 18px;color:#862633}}p{{white-space:pre-wrap;margin:8px 0}}.sheet-name{{font-weight:800;color:#862633;margin-bottom:12px}}
.table-wrap{{overflow:auto;margin:14px 0}}table{{border-collapse:collapse;width:100%;font-size:12px}}td{{border:1px solid #e8dfe2;padding:8px;min-width:80px;white-space:pre-wrap;vertical-align:top}}
tr:first-child{{background:#f2e8ea;color:#6F1D29;font-weight:800}}.notice{{padding:22px;border:1px solid #eadde0;border-radius:12px;background:#f8f7f7}}
a{{display:inline-block;background:#862633;color:#fff;text-decoration:none;padding:8px 14px;border-radius:8px}}.note{{color:#777;font-size:12px}}
</style></head><body><main><h1>{title}</h1>{body}</main></body></html>";
        return Content(html, "text/html; charset=utf-8");
    }
}