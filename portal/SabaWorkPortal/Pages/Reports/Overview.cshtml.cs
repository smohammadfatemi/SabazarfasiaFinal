using System.Security.Claims;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Reports;

[Authorize]
public sealed class OverviewModel(PortalDbContext db) : PageModel
{
    public sealed record RequestStatusRow(string Status, int Count);
    public sealed record PriorityRow(string Priority, int Count);
    public sealed record DepartmentRow(string Department, int Count, int Percent);
    public IReadOnlyList<DepartmentRow> DepartmentBreakdown { get; private set; } = [];
    public int TotalPersonnel { get; private set; }
    public int ActivePersonnel { get; private set; }
    public int FormerPersonnel { get; private set; }
    public int PersonnelStatusReview { get; private set; }
    public int NewHiresLast30Days { get; private set; }
    public IReadOnlyList<RequestStatusRow> RequestStatuses { get; private set; } = [];
    public IReadOnlyList<PriorityRow> RequestPriorities { get; private set; } = [];
    public int TotalRequests { get; private set; }
    public int OpenRequests { get; private set; }
    public int CriticalRequests { get; private set; }
    public int UnassignedRequests { get; private set; }
    public int ActiveProjects { get; private set; }
    public int OverdueTasks { get; private set; }
    public int OpenTasks { get; private set; }
    public int OverdueFollowUps { get; private set; }
    public int FollowUpsToday { get; private set; }
    public int OpenOpportunities { get; private set; }
    public decimal WeightedPipeline { get; private set; }
    public string CurrencyCode { get; private set; } = "واحد پول ثبت‌شده در فرصت‌ها";
    [BindProperty(SupportsGet = true)] public int? TimeZoneOffsetMinutes { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return Forbid();

        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync(cancellationToken);
        if (role is null || (!User.IsInRole("SuperAdmin") && role != "CompanyAdmin"))
            return Forbid();

        var now = DateTime.UtcNow;
        var offsetMinutes = TimeZoneOffsetMinutes ?? 0;
        if (offsetMinutes is < -840 or > 840) return BadRequest("اختلاف ساعت مرورگر معتبر نیست.");
        // JavaScript getTimezoneOffset is UTC minus local time. Convert the user's
        // local midnight boundaries back to UTC before querying persisted UTC dates.
        var localNow = now.AddMinutes(-offsetMinutes);
        var localDayStartUtc = DateTime.SpecifyKind(localNow.Date.AddMinutes(offsetMinutes), DateTimeKind.Utc);
        var nextLocalDayStartUtc = localDayStartUtc.AddDays(1);
        var requests = db.ServiceRequests.AsNoTracking();
        TotalRequests = await requests.CountAsync(cancellationToken);
        OpenRequests = await requests.CountAsync(x => x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته, cancellationToken);
        CriticalRequests = await requests.CountAsync(x => x.Priority == TicketPriority.فوری && x.Status != TicketStatus.حل_شده && x.Status != TicketStatus.بسته, cancellationToken);
        UnassignedRequests = await requests.CountAsync(x => x.AssignedTechnicianId == null || x.AssignedTechnicianId == "", cancellationToken);
        var requestStatusCounts = await requests.GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync(cancellationToken);
        RequestStatuses = requestStatusCounts
            .Select(x => new RequestStatusRow(x.Status.ToString(), x.Count)).ToList();
        var requestPriorityCounts = await requests.GroupBy(x => x.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync(cancellationToken);
        RequestPriorities = requestPriorityCounts
            .Select(x => new PriorityRow(x.Priority.ToString(), x.Count)).ToList();

        var tasks = db.ProjectTasks.AsNoTracking();
        OpenTasks = await tasks.CountAsync(x => x.Status != "تکمیل‌شده", cancellationToken);
        OverdueTasks = await tasks.CountAsync(x => x.Status != "تکمیل‌شده" && x.DueAt != null && x.DueAt < now, cancellationToken);
        ActiveProjects = await db.Projects.CountAsync(x => x.Status != "تکمیل‌شده", cancellationToken);
        // HR indicators are read from the portal's own tenant-scoped personnel records.
        // Tadbir remains an external finance source and is not a dependency for HR reporting.
        var personnel = db.Personnel.AsNoTracking();
        TotalPersonnel = await personnel.CountAsync(cancellationToken);
        ActivePersonnel = await personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Active, cancellationToken);
        FormerPersonnel = await personnel.CountAsync(x => x.EmploymentStatus == PersonnelEmploymentStatus.Terminated, cancellationToken);
        PersonnelStatusReview = await personnel.CountAsync(x => !x.EmploymentStatusConfirmed, cancellationToken);
        var hireDateFloor = DateOnly.FromDateTime(now.AddDays(-30));
        NewHiresLast30Days = await personnel.CountAsync(x => x.HireDate != null && x.HireDate >= hireDateFloor, cancellationToken);
        var departmentRows = await personnel
            .GroupBy(x => x.Department == "" ? "\u0628\u062f\u0648\u0646 \u0648\u0627\u062d\u062f \u0633\u0627\u0632\u0645\u0627\u0646\u06cc" : x.Department)
            .Select(g => new { Department = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Department)
            .Take(7).ToListAsync(cancellationToken);
        var largestDepartment = departmentRows.Select(x => x.Count).DefaultIfEmpty(0).Max();
        DepartmentBreakdown = departmentRows
            .Select(x => new DepartmentRow(x.Department, x.Count,
                largestDepartment == 0 ? 0 : Math.Max(6, (int)Math.Round(x.Count * 100d / largestDepartment))))
            .ToList();

        var customers = db.CrmCustomers.AsNoTracking();
        OverdueFollowUps = await customers.CountAsync(x => x.NextFollowUpAt != null && x.NextFollowUpAt <= now && x.Status != CrmCustomerStatus.Inactive, cancellationToken);
        FollowUpsToday = await customers.CountAsync(x => x.NextFollowUpAt >= localDayStartUtc && x.NextFollowUpAt < nextLocalDayStartUtc && x.Status != CrmCustomerStatus.Inactive, cancellationToken);

        var opportunities = db.CrmOpportunities.AsNoTracking()
            .Where(x => x.Stage != CrmOpportunityStage.Won && x.Stage != CrmOpportunityStage.Lost);
        OpenOpportunities = await opportunities.CountAsync(cancellationToken);
        // Do not add values from different currencies. The pipeline total is shown only
        // when every open opportunity has the same currency code.
        var currencies = await opportunities.Where(x => x.Amount != null)
            .Select(x => x.CurrencyCode).Distinct().Take(2).ToListAsync(cancellationToken);
        if (currencies.Count == 1 && !string.IsNullOrWhiteSpace(currencies[0]))
        {
            CurrencyCode = currencies[0]!;
            WeightedPipeline = await opportunities.Where(x => x.Amount != null)
                .SumAsync(x => x.Amount!.Value * x.ProbabilityPercent / 100m, cancellationToken);
        }
        else if (currencies.Count == 0)
        {
            WeightedPipeline = 0;
            CurrencyCode = "مبلغ ثبت نشده";
        }
        else
        {
            CurrencyCode = "چندارزی؛ جمع نمایش داده نمی‌شود";
            WeightedPipeline = 0;
        }

        return Page();
    }

    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        // Reuse the exact same company-membership authorization and tenant-scoped queries
        // as the on-screen report; never create a broader export-only data path.
        var pageResult = await OnGetAsync(cancellationToken);
        if (pageResult is not PageResult) return pageResult;

        using var workbook = new XLWorkbook();
        var summary = workbook.Worksheets.Add("شاخص‌های مدیریتی");
        summary.Cell(1, 1).Value = "شاخص";
        summary.Cell(1, 2).Value = "مقدار";
        var metrics = new (string Name, string Value)[]
        {
            ("کل درخواست‌ها", TotalRequests.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("درخواست‌های باز", OpenRequests.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("درخواست‌های فوری", CriticalRequests.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("درخواست‌های بدون مسئول", UnassignedRequests.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("پروژه‌های فعال", ActiveProjects.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("وظایف باز", OpenTasks.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("وظایف عقب‌افتاده", OverdueTasks.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("پیگیری‌های معوق", OverdueFollowUps.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("پیگیری‌های امروز", FollowUpsToday.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("فرصت‌های فروش باز", OpenOpportunities.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("ارزش وزنی قیف فروش", WeightedPipeline.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)),
            ("واحد پول قیف", CurrencyCode),
            ("\u06a9\u0644 \u06a9\u0627\u0631\u06a9\u0646\u0627\u0646", TotalPersonnel.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("\u06a9\u0627\u0631\u06a9\u0646\u0627\u0646 \u0641\u0639\u0627\u0644", ActivePersonnel.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("\u062e\u0627\u062a\u0645\u0647 \u0647\u0645\u06a9\u0627\u0631\u06cc", FormerPersonnel.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("\u0646\u06cc\u0627\u0632\u0645\u0646\u062f \u062a\u0623\u06cc\u06cc\u062f \u0648\u0636\u0639\u06cc\u062a \u0647\u0645\u06a9\u0627\u0631\u06cc", PersonnelStatusReview.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("\u0627\u0633\u062a\u062e\u062f\u0627\u0645 \u062f\u0631 \u06f3\u06f0 \u0631\u0648\u0632 \u0627\u062e\u06cc\u0631", NewHiresLast30Days.ToString(System.Globalization.CultureInfo.InvariantCulture))
        };
        for (var i = 0; i < metrics.Length; i++)
        {
            summary.Cell(i + 2, 1).Value = metrics[i].Name;
            summary.Cell(i + 2, 2).Value = metrics[i].Value;
        }
        summary.Cell(metrics.Length + 3, 1).Value = "زمان تهیه گزارش (UTC)";
        summary.Cell(metrics.Length + 3, 2).Value = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        // Keep numeric metrics as real Excel numbers so users can sort, sum and chart them.
        summary.Cell(2, 2).Value = TotalRequests;
        summary.Cell(3, 2).Value = OpenRequests;
        summary.Cell(4, 2).Value = CriticalRequests;
        summary.Cell(5, 2).Value = UnassignedRequests;
        summary.Cell(6, 2).Value = ActiveProjects;
        summary.Cell(7, 2).Value = OpenTasks;
        summary.Cell(8, 2).Value = OverdueTasks;
        summary.Cell(9, 2).Value = OverdueFollowUps;
        summary.Cell(10, 2).Value = FollowUpsToday;
        summary.Cell(11, 2).Value = OpenOpportunities;
        summary.Cell(12, 2).Value = WeightedPipeline;
        summary.Cell(14, 2).Value = TotalPersonnel;
        summary.Cell(15, 2).Value = ActivePersonnel;
        summary.Cell(16, 2).Value = FormerPersonnel;
        summary.Cell(17, 2).Value = PersonnelStatusReview;
        summary.Cell(18, 2).Value = NewHiresLast30Days;
        summary.Range(14, 2, 18, 2).Style.NumberFormat.Format = "#,##0";
        summary.Range(2, 2, 11, 2).Style.NumberFormat.Format = "#,##0";
        summary.Cell(12, 2).Style.NumberFormat.Format = "#,##0.00";
        summary.Range(1, 1, 1, 2).Style.Font.Bold = true;
        summary.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        summary.SheetView.FreezeRows(1);
        summary.Columns().AdjustToContents(1, 60);

        AddBreakdownSheet(workbook, "وضعیت درخواست‌ها", "وضعیت", RequestStatuses.Select(x => (x.Status, x.Count)));
        AddBreakdownSheet(workbook, "اولویت درخواست‌ها", "اولویت", RequestPriorities.Select(x => (x.Priority, x.Count)));
        AddBreakdownSheet(workbook, "\u0648\u0627\u062d\u062f\u0647\u0627\u06cc \u0633\u0627\u0632\u0645\u0627\u0646\u06cc", "\u0648\u0627\u062d\u062f", DepartmentBreakdown.Select(x => (x.Department, x.Count)));

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return File(output.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Saba-Company-Operations-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }

    private static void AddBreakdownSheet(XLWorkbook workbook, string sheetName, string firstColumn,
        IEnumerable<(string Label, int Count)> rows)
    {
        var sheet = workbook.Worksheets.Add(sheetName);
        sheet.Cell(1, 1).Value = firstColumn;
        sheet.Cell(1, 2).Value = "تعداد";
        var index = 2;
        foreach (var row in rows)
        {
            sheet.Cell(index, 1).Value = row.Label;
            sheet.Cell(index, 2).Value = row.Count;
            index++;
        }
        sheet.Range(1, 1, 1, 2).Style.Font.Bold = true;
        sheet.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents(1, 60);
    }

}
