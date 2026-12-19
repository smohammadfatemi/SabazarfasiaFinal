using System.Security.Claims;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Reports;

[Authorize]
public sealed class BuilderModel(PortalDbContext db, MenuPermissionService menuPermissions) : PageModel
{
    public sealed record ReportRow(
        DateTime DateUtc,
        string Reference,
        string Status,
        string Item,
        decimal Quantity,
        decimal? Amount,
        string? Currency,
        string Details);

    [BindProperty(SupportsGet = true)] public string ReportType { get; set; } = "orders";
    [BindProperty(SupportsGet = true)] public string? FromDate { get; set; }
    [BindProperty(SupportsGet = true)] public string? ToDate { get; set; }
    public string ReportTitle { get; private set; } = "گزارش سفارش‌های تولید";
    public IReadOnlyList<ReportRow> Rows { get; private set; } = [];
    public DateTime EffectiveFrom { get; private set; }
    public DateTime EffectiveTo { get; private set; }
    public string? ErrorMessage { get; private set; }

    private async Task<int?> AuthorizedCompanyIdAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null)
            return null;

        var membership = await db.CompanyMemberships.AsNoTracking()
            .AnyAsync(x => x.CompanyId == companyId.Value
                && x.UserId == userId
                && x.IsActive, cancellationToken);
        if (!membership)
            return null;

        var menuKeys = await menuPermissions.GetAllowedMenuKeysAsync(User);
        if (!menuKeys.Contains("Reports") && !User.IsInRole("SuperAdmin"))
            return null;

        return companyId.Value;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var companyId = await AuthorizedCompanyIdAsync(cancellationToken);
        if (companyId is null)
            return Forbid();

        var defaultFrom = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-30));
        var defaultTo = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        if (string.IsNullOrWhiteSpace(FromDate))
            FromDate = PersianDateFormatter.FormatLocal(defaultFrom.ToDateTime(TimeOnly.MinValue));
        if (string.IsNullOrWhiteSpace(ToDate))
            ToDate = PersianDateFormatter.FormatLocal(defaultTo.ToDateTime(TimeOnly.MinValue));

        if (!PersianDateParser.TryParseDate(FromDate, out var fromDate)
            || !PersianDateParser.TryParseDate(ToDate, out var toDate))
        {
            EffectiveFrom = DateTime.SpecifyKind(defaultFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            EffectiveTo = DateTime.SpecifyKind(defaultTo.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            ErrorMessage = "تاریخ‌ها را به شکل شمسی سال/ماه/روز وارد کنید؛ نمونه: ۱۴۰۵/۰۹/۲۰.";
            return Page();
        }

        EffectiveFrom = DateTime.SpecifyKind(fromDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        EffectiveTo = DateTime.SpecifyKind(toDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        FromDate = PersianDateFormatter.FormatLocal(EffectiveFrom);
        ToDate = PersianDateFormatter.FormatLocal(EffectiveTo);

        if (EffectiveFrom > EffectiveTo)
        {
            ErrorMessage = "تاریخ شروع نباید بعد از تاریخ پایان باشد.";
            return Page();
        }
        if ((EffectiveTo - EffectiveFrom).TotalDays > 366)
        {
            ErrorMessage = "بازه گزارش حداکثر می‌تواند ۳۶۶ روز باشد.";
            return Page();
        }

        var endExclusive = EffectiveTo.AddDays(1);
        switch ((ReportType ?? "").Trim().ToLowerInvariant())
        {
            case "orders":
                ReportType = "orders";
                ReportTitle = "گزارش سفارش‌های تولید";
                Rows = await db.ProductionOrders.AsNoTracking()
                    .Where(order => order.CompanyId == companyId.Value
                        && order.PlannedStartUtc >= EffectiveFrom
                        && order.PlannedStartUtc < endExclusive)
                    .Join(db.InventoryItems.AsNoTracking(),
                        order => new { order.CompanyId, Id = order.ProductItemId },
                        item => new { item.CompanyId, Id = item.Id },
                        (order, item) => new { order, item })
                    .OrderByDescending(x => x.order.PlannedStartUtc)
                    .Take(5000)
                    .Select(x => new ReportRow(
                        x.order.PlannedStartUtc,
                        x.order.OrderNumber,
                        x.order.Status.ToString(),
                        x.item.Sku + " - " + x.item.Name + " (" + x.item.Unit + ")",
                        x.order.PlannedQuantity,
                        null,
                        null,
                        $"سالم: {x.order.GoodQuantity}; ضایعات: {x.order.ScrapQuantity}; دوباره‌کاری: {x.order.ReworkQuantity}"))
                    .ToListAsync(cancellationToken);
                break;

            case "issues":
                ReportType = "issues";
                ReportTitle = "گزارش حواله و مصرف مواد";
                Rows = await db.ProductionMaterialIssues.AsNoTracking()
                    .Where(issue => issue.CompanyId == companyId.Value
                        && issue.IssuedAtUtc >= EffectiveFrom
                        && issue.IssuedAtUtc < endExclusive)
                    .Join(db.ProductionOrders.AsNoTracking(),
                        issue => new { issue.CompanyId, Id = issue.ProductionOrderId },
                        order => new { order.CompanyId, Id = order.Id },
                        (issue, order) => new { issue, order })
                    .Join(db.InventoryItems.AsNoTracking(),
                        pair => new { pair.issue.CompanyId, Id = pair.issue.ComponentItemId },
                        item => new { item.CompanyId, Id = item.Id },
                        (pair, item) => new { pair.issue, pair.order, item })
                    .OrderByDescending(x => x.issue.IssuedAtUtc)
                    .Take(5000)
                    .Select(x => new ReportRow(
                        x.issue.IssuedAtUtc,
                        x.order.OrderNumber,
                        x.issue.ValuationMethod.ToString(),
                        x.item.Sku + " - " + x.item.Name + " (" + x.item.Unit + ")",
                        x.issue.Quantity,
                        x.issue.ExtendedCost,
                        x.issue.CurrencyCode,
                        "شناسه لات: " + x.issue.InventoryLotId))
                    .ToListAsync(cancellationToken);
                break;

            case "costs":
                ReportType = "costs";
                ReportTitle = "گزارش هزینه‌های واقعی تولید";
                Rows = await db.ProductionCostEntries.AsNoTracking()
                    .Where(cost => cost.CompanyId == companyId.Value
                        && cost.OccurredAtUtc >= EffectiveFrom
                        && cost.OccurredAtUtc < endExclusive)
                    .Join(db.ProductionOrders.AsNoTracking(),
                        cost => new { cost.CompanyId, Id = cost.ProductionOrderId },
                        order => new { order.CompanyId, Id = order.Id },
                        (cost, order) => new { cost, order })
                    .OrderByDescending(x => x.cost.OccurredAtUtc)
                    .Take(5000)
                    .Select(x => new ReportRow(
                        x.cost.OccurredAtUtc,
                        x.order.OrderNumber,
                        x.cost.Category.ToString(),
                        x.cost.Description,
                        x.cost.QuantitySnapshot ?? 0m,
                        x.cost.Amount,
                        x.cost.CurrencyCode,
                        x.cost.UnitRateSnapshot == null ? "" : "نرخ واحد: " + x.cost.UnitRateSnapshot.Value))
                    .ToListAsync(cancellationToken);
                break;

            default:
                ErrorMessage = "نوع گزارش انتخاب‌شده معتبر نیست.";
                ReportType = "orders";
                return Page();
        }

        return Page();
    }

    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult)
            return pageResult;

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("گزارش");
        var headers = new[] { "تاریخ شمسی", "مرجع", "وضعیت / نوع", "کالا / شرح", "مقدار", "مبلغ", "واحد پول", "جزئیات" };
        for (var i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        for (var i = 0; i < Rows.Count; i++)
        {
            var row = Rows[i];
            var r = i + 2;
            sheet.Cell(r, 1).Value = PersianDateFormatter.FormatLocal(row.DateUtc);
            sheet.Cell(r, 2).Value = row.Reference;
            sheet.Cell(r, 3).Value = row.Status;
            sheet.Cell(r, 4).Value = row.Item;
            sheet.Cell(r, 5).Value = row.Quantity;
            if (row.Amount is not null)
                sheet.Cell(r, 6).Value = row.Amount.Value;
            sheet.Cell(r, 7).Value = row.Currency;
            sheet.Cell(r, 8).Value = row.Details;
        }

        sheet.Row(1).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents(1, 60);
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return File(output.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Saba-Report-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }
}