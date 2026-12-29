using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.CRM;

[Authorize(Roles = "SuperAdmin,CompanyAdmin")]
public class SalesReportModel(PortalDbContext db) : PageModel
{
    public sealed record CurrencyValueRow(string CurrencyCode, decimal QuotedAmount, decimal AcceptedAmount);

    public sealed record StaffRow(string UserId, string Name, int Customers, int Activities,
        int Calls, int Meetings, int FollowUpsSet, int OverdueCustomers, int NoRecentActivity, int NewCustomers, int ImportedCalls, int AnsweredVoipCalls, int MissedVoipCalls, int MissedCallFollowUps, int ConvertedLeads, int PriceRequests, int DraftPriceRequests, int SubmittedPriceRequests, int QuotedPriceRequests, int AcceptedPriceRequests, int RejectedPriceRequests, int ExpiredPriceRequests, int CancelledPriceRequests);

    public IReadOnlyList<StaffRow> Staff { get; private set; } = [];
    public IReadOnlyList<CurrencyValueRow> PriceValueByCurrency { get; private set; } = [];
    public int Days { get; private set; } = 30;
    public int TotalCustomers { get; private set; }
    public int TotalActivities { get; private set; }
    public int OverdueCustomers { get; private set; }
    public int ActiveStaff { get; private set; }
    public int CustomersWithoutRecentActivity { get; private set; }
    public int NewCustomersInPeriod { get; private set; }
    public int NewLeadCustomersInPeriod { get; private set; }
    public int NewActiveCustomersInPeriod { get; private set; }
    public int NewInactiveCustomersInPeriod { get; private set; }
    public int LinkedImportedCallsInPeriod { get; private set; }
    public int LinkedAnsweredVoipCalls { get; private set; }
    public int LinkedMissedVoipCalls { get; private set; }
    public int ConvertedLeadsInPeriod { get; private set; }
    public int PriceRequestsInPeriod { get; private set; }
    public int DraftPriceRequests { get; private set; }
    public int SubmittedPriceRequests { get; private set; }
    public int QuotedPriceRequests { get; private set; }
    public int AcceptedPriceRequests { get; private set; }
    public int RejectedPriceRequests { get; private set; }
    public int ExpiredPriceRequests { get; private set; }
    public int CancelledPriceRequests { get; private set; }
    public DateTime SinceUtc { get; private set; }

    public async Task<IActionResult> OnGetAsync(int days = 30)
    {
        if (db.CurrentCompanyId is null) return Forbid();
        Days = days is 7 or 30 or 90 ? days : 30;
        var now = DateTime.UtcNow;
        SinceUtc = now.AddDays(-Days);

        var activityStats = await db.CrmActivities.AsNoTracking()
            .Where(x => x.OccurredAt >= SinceUtc && x.OccurredAt <= now)
            .GroupBy(x => x.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                Count = g.Count(),
                Calls = g.Count(x => x.ActivityType == "تماس"),
                Meetings = g.Count(x => x.ActivityType == "جلسه"),
                FollowUps = g.Count(x => x.NextFollowUpAt != null)
            }).ToListAsync();

        var customerStats = await db.CrmCustomers.AsNoTracking()
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var newCustomerStats = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.CreatedAt >= SinceUtc && x.CreatedAt <= now)
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var newCustomerFunnelStats = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.CreatedAt >= SinceUtc && x.CreatedAt <= now)
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var importedCallStats = await db.VoipCalls.AsNoTracking()
            .Where(x => x.CustomerId != null && x.StartedAtUtc >= SinceUtc && x.StartedAtUtc <= now)
            .GroupBy(x => x.Customer!.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count(), Answered = g.Count(x => x.Disposition == "ANSWERED"), Missed = g.Count(x => x.Disposition == "NO ANSWER" || x.Disposition == "BUSY" || x.Disposition == "FAILED" || x.Disposition == "CONGESTION" || x.Disposition == "CHANUNAVAIL") })
            .ToListAsync();

        var quickOutcomeStats = await db.CrmActivities.AsNoTracking()
            .Where(x => x.OccurredAt >= SinceUtc && x.OccurredAt <= now && x.ActivityType == "تماس")
            .GroupBy(x => x.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                Converted = g.Count(x => x.Summary.StartsWith("تبدیل به مشتری فعال"))
            }).ToListAsync();

        var missedCallFollowUpStats = await db.CrmActivities.AsNoTracking()
            .Where(x => x.OccurredAt >= SinceUtc && x.OccurredAt <= now &&
                x.ActivityType == "پیگیری تماس" && x.Summary.Contains("[voip-call:"))
            .GroupBy(x => x.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        var priceRequestStats = await db.CrmPriceRequests.AsNoTracking()
            .Where(x => x.RequestedAtUtc >= SinceUtc && x.RequestedAtUtc <= now)
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new
            {
                UserId = g.Key,
                Count = g.Count(),
                Draft = g.Count(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Draft),
                Submitted = g.Count(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Submitted),
                Quoted = g.Count(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Quoted),
                Accepted = g.Count(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Accepted),
                Rejected = g.Count(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Rejected),
                Expired = g.Count(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Expired),
                Cancelled = g.Count(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Cancelled)
            }).ToListAsync();

        // Keep currencies separate: aggregating different currency units would be misleading.
        var priceValueRows = await db.CrmPriceRequests.AsNoTracking()
            .Where(x => x.RequestedAtUtc >= SinceUtc && x.RequestedAtUtc <= now &&
                x.Amount.HasValue && x.CurrencyCode != null)
            .Where(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Quoted ||
                       x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Accepted)
            .GroupBy(x => x.CurrencyCode!)
            .Select(g => new
            {
                CurrencyCode = g.Key,
                QuotedAmount = g.Sum(x => x.Amount ?? 0m),
                AcceptedAmount = g.Sum(x => x.Status == SabaWorkPortal.Models.CrmPriceRequestStatus.Accepted ? x.Amount ?? 0m : 0m)
            })
            .OrderBy(x => x.CurrencyCode)
            .ToListAsync();
        PriceValueByCurrency = priceValueRows
            .Select(x => new CurrencyValueRow(x.CurrencyCode, x.QuotedAmount, x.AcceptedAmount))
            .ToList();

        // Keep this as a correlated NOT EXISTS query. Materializing every recently active
        // customer ID first can consume substantial memory and exceed SQL Server's
        // parameter limit when the customer base grows.
        var staleCustomerStats = await db.CrmCustomers.AsNoTracking()
            .Where(customer => !db.CrmActivities.Any(activity =>
                activity.CustomerId == customer.Id &&
                activity.OccurredAt >= now.AddDays(-30) &&
                activity.OccurredAt <= now))
            .GroupBy(customer => customer.OwnerUserId)
            .Select(group => new { UserId = group.Key, Count = group.Count() })
            .ToListAsync();

        var overdueStats = await db.CrmCustomers.AsNoTracking()
            .Where(x => x.NextFollowUpAt != null && x.NextFollowUpAt <= now)
            .GroupBy(x => x.OwnerUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync();

        TotalCustomers = customerStats.Sum(x => x.Count);
        TotalActivities = activityStats.Sum(x => x.Count);
        OverdueCustomers = overdueStats.Sum(x => x.Count);
        CustomersWithoutRecentActivity = staleCustomerStats.Sum(x => x.Count);
        NewCustomersInPeriod = newCustomerStats.Sum(x => x.Count);
        NewLeadCustomersInPeriod = newCustomerFunnelStats.Where(x => x.Status == SabaWorkPortal.Models.CrmCustomerStatus.Lead).Sum(x => x.Count);
        NewActiveCustomersInPeriod = newCustomerFunnelStats.Where(x => x.Status == SabaWorkPortal.Models.CrmCustomerStatus.Active).Sum(x => x.Count);
        NewInactiveCustomersInPeriod = newCustomerFunnelStats.Where(x => x.Status == SabaWorkPortal.Models.CrmCustomerStatus.Inactive).Sum(x => x.Count);
        LinkedImportedCallsInPeriod = importedCallStats.Sum(x => x.Count);
        LinkedAnsweredVoipCalls = importedCallStats.Sum(x => x.Answered);
        LinkedMissedVoipCalls = importedCallStats.Sum(x => x.Missed);
        ConvertedLeadsInPeriod = quickOutcomeStats.Sum(x => x.Converted);
        PriceRequestsInPeriod = priceRequestStats.Sum(x => x.Count);
        DraftPriceRequests = priceRequestStats.Sum(x => x.Draft);
        SubmittedPriceRequests = priceRequestStats.Sum(x => x.Submitted);
        QuotedPriceRequests = priceRequestStats.Sum(x => x.Quoted);
        AcceptedPriceRequests = priceRequestStats.Sum(x => x.Accepted);
        RejectedPriceRequests = priceRequestStats.Sum(x => x.Rejected);
        ExpiredPriceRequests = priceRequestStats.Sum(x => x.Expired);
        CancelledPriceRequests = priceRequestStats.Sum(x => x.Cancelled);

        var ids = activityStats.Select(x => x.UserId)
            .Concat(customerStats.Select(x => x.UserId))
            .Concat(staleCustomerStats.Select(x => x.UserId))
            .Concat(newCustomerStats.Select(x => x.UserId))
            .Concat(importedCallStats.Select(x => x.UserId))
            .Concat(quickOutcomeStats.Select(x => x.UserId))
            .Concat(missedCallFollowUpStats.Select(x => x.UserId))
            .Concat(priceRequestStats.Select(x => x.UserId))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct().ToArray();

        var users = await db.Users.AsNoTracking().Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, x.DisplayName, x.UserName })
            .ToDictionaryAsync(x => x.Id);

        var activityByUser = activityStats.ToDictionary(x => x.UserId);
        var customersByUser = customerStats.ToDictionary(x => x.UserId, x => x.Count);
        var overdueByUser = overdueStats.ToDictionary(x => x.UserId, x => x.Count);
        var staleByUser = staleCustomerStats.ToDictionary(x => x.UserId, x => x.Count);
        var newByUser = newCustomerStats.ToDictionary(x => x.UserId, x => x.Count);
        var importedCallsByUser = importedCallStats.ToDictionary(x => x.UserId, x => x.Count);
        var answeredCallsByUser = importedCallStats.ToDictionary(x => x.UserId, x => x.Answered);
        var missedCallsByUser = importedCallStats.ToDictionary(x => x.UserId, x => x.Missed);
        var convertedByUser = quickOutcomeStats.ToDictionary(x => x.UserId, x => x.Converted);
        var missedCallFollowUpsByUser = missedCallFollowUpStats.ToDictionary(x => x.UserId, x => x.Count);
        var priceRequestsByUser = priceRequestStats.ToDictionary(x => x.UserId, x => x.Count);
        var draftPriceByUser = priceRequestStats.ToDictionary(x => x.UserId, x => x.Draft);
        var submittedPriceByUser = priceRequestStats.ToDictionary(x => x.UserId, x => x.Submitted);
        var quotedPriceByUser = priceRequestStats.ToDictionary(x => x.UserId, x => x.Quoted);
        var acceptedPriceByUser = priceRequestStats.ToDictionary(x => x.UserId, x => x.Accepted);
        var rejectedPriceByUser = priceRequestStats.ToDictionary(x => x.UserId, x => x.Rejected);
        var expiredPriceByUser = priceRequestStats.ToDictionary(x => x.UserId, x => x.Expired);
        var cancelledPriceByUser = priceRequestStats.ToDictionary(x => x.UserId, x => x.Cancelled);

        Staff = ids.Select(id =>
        {
            users.TryGetValue(id, out var user);
            activityByUser.TryGetValue(id, out var activity);
            customersByUser.TryGetValue(id, out var customers);
            overdueByUser.TryGetValue(id, out var overdue);
            staleByUser.TryGetValue(id, out var stale);
            newByUser.TryGetValue(id, out var newCustomers);
            importedCallsByUser.TryGetValue(id, out var importedCalls);
            answeredCallsByUser.TryGetValue(id, out var answeredVoip);
            missedCallsByUser.TryGetValue(id, out var missedVoip);
            convertedByUser.TryGetValue(id, out var convertedLeads);
            missedCallFollowUpsByUser.TryGetValue(id, out var missedCallFollowUps);
            priceRequestsByUser.TryGetValue(id, out var priceRequests);
            draftPriceByUser.TryGetValue(id, out var draftPrices);
            submittedPriceByUser.TryGetValue(id, out var submittedPrices);
            quotedPriceByUser.TryGetValue(id, out var quotedPrices);
            acceptedPriceByUser.TryGetValue(id, out var acceptedPrices);
            rejectedPriceByUser.TryGetValue(id, out var rejectedPrices);
            expiredPriceByUser.TryGetValue(id, out var expiredPrices);
            cancelledPriceByUser.TryGetValue(id, out var cancelledPrices);
            return new StaffRow(id,
                string.IsNullOrWhiteSpace(user?.DisplayName) ? (user?.UserName ?? "کاربر") : user.DisplayName,
                customers, activity?.Count ?? 0, activity?.Calls ?? 0, activity?.Meetings ?? 0,
                activity?.FollowUps ?? 0, overdue, stale, newCustomers, importedCalls, answeredVoip, missedVoip, missedCallFollowUps, convertedLeads, priceRequests, draftPrices, submittedPrices, quotedPrices, acceptedPrices, rejectedPrices, expiredPrices, cancelledPrices);
        }).OrderByDescending(x => x.Activities).ThenByDescending(x => x.Customers).ToList();

        ActiveStaff = Staff.Count;
        return Page();
    }

    public async Task<IActionResult> OnGetExportAsync(int days = 30)
    {
        var pageResult = await OnGetAsync(days);
        if (pageResult is not PageResult) return pageResult;

        static string CsvCell(string? value)
        {
            value ??= "";
            // Prevent spreadsheet formula execution, including values prefixed by whitespace.
            var firstNonWhitespace = value.FirstOrDefault(character => !char.IsWhiteSpace(character));
            if (firstNonWhitespace is '=' or '+' or '-' or '@')
                value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        var rows = new List<string>
        {
            string.Join(",", new[] { "کارشناس", "مشتری جدید", "کل مشتریان", "تماس CDR مرتبط", "تماس پاسخ‌داده", "تماس بی‌پاسخ", "پیگیری تماس بی‌پاسخ ثبت‌شده", "تبدیل", "درخواست قیمت", "پیش‌نویس قیمت", "ارسال‌شده قیمت", "قیمت اعلام‌شده", "پذیرفته‌شده قیمت", "ردشده قیمت", "منقضی قیمت", "لغوشده قیمت", "کل فعالیت‌ها", "تماس CRM", "جلسه", "پیگیری ثبت‌شده", "پیگیری معوق", "بدون فعالیت ۳۰ روز" }.Select(CsvCell))
        };

        foreach (var person in Staff)
        {
            rows.Add(string.Join(",", new[]
            {
                CsvCell(person.Name),
                person.NewCustomers.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.Customers.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.ImportedCalls.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.AnsweredVoipCalls.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.MissedVoipCalls.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.MissedCallFollowUps.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.ConvertedLeads.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.PriceRequests.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.DraftPriceRequests.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.SubmittedPriceRequests.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.QuotedPriceRequests.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.AcceptedPriceRequests.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.RejectedPriceRequests.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.ExpiredPriceRequests.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.CancelledPriceRequests.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.Activities.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.Calls.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.Meetings.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.FollowUpsSet.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.OverdueCustomers.ToString(System.Globalization.CultureInfo.InvariantCulture),
                person.NoRecentActivity.ToString(System.Globalization.CultureInfo.InvariantCulture)
            }));
        }

        // Append company-scoped funnel and currency summaries using the same CSV column count.
        rows.Add("");
        rows.Add(string.Join(",", new[] { "خلاصه قیف مشتریان جدید", "تعداد", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" }.Select(CsvCell)));
        rows.Add(string.Join(",", new[] { "سرنخ‌های جدید (وضعیت فعلی)", NewLeadCustomersInPeriod.ToString(System.Globalization.CultureInfo.InvariantCulture), "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" }.Select(CsvCell)));
        rows.Add(string.Join(",", new[] { "مشتریان فعال جدید (وضعیت فعلی)", NewActiveCustomersInPeriod.ToString(System.Globalization.CultureInfo.InvariantCulture), "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" }.Select(CsvCell)));
        rows.Add(string.Join(",", new[] { "مشتریان غیرفعال جدید (وضعیت فعلی)", NewInactiveCustomersInPeriod.ToString(System.Globalization.CultureInfo.InvariantCulture), "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" }.Select(CsvCell)));
        rows.Add(string.Join(",", new[] { "کل مشتریان ایجادشده در بازه", NewCustomersInPeriod.ToString(System.Globalization.CultureInfo.InvariantCulture), "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" }.Select(CsvCell)));

        if (PriceValueByCurrency.Count > 0)
        {
            rows.Add("");
            rows.Add(string.Join(",", new[] { "خلاصه مبالغ درخواست‌های قیمت", "ارز", "مجموع اعلام‌شده", "مجموع پذیرفته‌شده", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "" }.Select(CsvCell)));
            foreach (var value in PriceValueByCurrency)
            {
                rows.Add(string.Join(",", new[]
                {
                    CsvCell("مبالغ به تفکیک ارز"),
                    CsvCell(value.CurrencyCode),
                    value.QuotedAmount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    value.AcceptedAmount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", ""
                }));
            }
        }

        var csv = string.Join("\r\n", rows) + "\r\n";
        var bytes = System.Text.Encoding.UTF8.GetPreamble()
            .Concat(System.Text.Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"crm-sales-report-{Days}-days-{DateTime.UtcNow:yyyyMMdd}.csv");
    }



    public async Task<IActionResult> OnGetExcelAsync(int days = 30)
    {
        var pageResult = await OnGetAsync(days);
        if (pageResult is not PageResult) return pageResult;

        using var workbook = new XLWorkbook();
        var staffSheet = workbook.Worksheets.Add("عملکرد کارشناسان");
        var headers = new[]
        {
            "کارشناس", "مشتری جدید", "کل مشتریان", "تماس CDR مرتبط", "تماس پاسخ‌داده",
            "تماس بی‌پاسخ", "پیگیری تماس بی‌پاسخ", "تبدیل ثبت‌شده", "درخواست قیمت",
            "پیش‌نویس", "ارسال‌شده", "قیمت اعلام‌شده", "پذیرفته‌شده", "ردشده",
            "منقضی", "لغوشده", "کل فعالیت‌ها", "تماس CRM", "جلسه",
            "موعد پیگیری ثبت‌شده", "پیگیری معوق", "بدون فعالیت ۳۰ روز"
        };
        for (var i = 0; i < headers.Length; i++) staffSheet.Cell(1, i + 1).Value = headers[i];
        for (var i = 0; i < Staff.Count; i++)
        {
            var x = Staff[i]; var r = i + 2;
            var values = new object[]
            {
                x.Name, x.NewCustomers, x.Customers, x.ImportedCalls, x.AnsweredVoipCalls,
                x.MissedVoipCalls, x.MissedCallFollowUps, x.ConvertedLeads, x.PriceRequests,
                x.DraftPriceRequests, x.SubmittedPriceRequests, x.QuotedPriceRequests,
                x.AcceptedPriceRequests, x.RejectedPriceRequests, x.ExpiredPriceRequests,
                x.CancelledPriceRequests, x.Activities, x.Calls, x.Meetings,
                x.FollowUpsSet, x.OverdueCustomers, x.NoRecentActivity
            };
            for (var col = 0; col < values.Length; col++) staffSheet.Cell(r, col + 1).Value = XLCellValue.FromObject(values[col]);
        }
        staffSheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        staffSheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        staffSheet.SheetView.FreezeRows(1); staffSheet.Columns().AdjustToContents(1, 60);

        var summary = workbook.Worksheets.Add("خلاصه");
        var summaryRows = new (string Label, object Value)[]
        {
            ("بازه گزارش (روز)", Days), ("کل مشتریان", TotalCustomers), ("کل فعالیت‌ها", TotalActivities),
            ("پیگیری‌های معوق", OverdueCustomers), ("کارشناسان فعال", ActiveStaff),
            ("مشتریان بدون فعالیت ۳۰ روز", CustomersWithoutRecentActivity),
            ("مشتریان جدید در بازه", NewCustomersInPeriod),
            ("سرنخ‌های جدید (وضعیت فعلی)", NewLeadCustomersInPeriod),
            ("مشتریان فعال جدید (وضعیت فعلی)", NewActiveCustomersInPeriod),
            ("مشتریان غیرفعال جدید (وضعیت فعلی)", NewInactiveCustomersInPeriod),
            ("تماس‌های CDR مرتبط", LinkedImportedCallsInPeriod),
            ("تماس‌های پاسخ‌داده‌شده", LinkedAnsweredVoipCalls), ("تماس‌های بی‌پاسخ", LinkedMissedVoipCalls),
            ("تبدیل‌های ثبت‌شده", ConvertedLeadsInPeriod),
            ("درخواست‌های قیمت", PriceRequestsInPeriod),
            ("درخواست قیمت پیش‌نویس", DraftPriceRequests),
            ("درخواست قیمت ارسال‌شده", SubmittedPriceRequests),
            ("پیشنهاد قیمت اعلام‌شده", QuotedPriceRequests),
            ("پیشنهاد قیمت پذیرفته‌شده", AcceptedPriceRequests),
            ("پیشنهاد قیمت ردشده", RejectedPriceRequests),
            ("پیشنهاد قیمت منقضی", ExpiredPriceRequests),
            ("درخواست قیمت لغوشده", CancelledPriceRequests)
        };
        summary.Cell(1, 1).Value = "شاخص"; summary.Cell(1, 2).Value = "مقدار";
        for (var i = 0; i < summaryRows.Length; i++)
        {
            summary.Cell(i + 2, 1).Value = summaryRows[i].Label;
            summary.Cell(i + 2, 2).Value = XLCellValue.FromObject(summaryRows[i].Value);
        }
        summary.Range(1, 1, 1, 2).Style.Font.Bold = true;
        summary.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#FCE7D3");
        var currencySheet = workbook.Worksheets.Add("مبالغ به تفکیک ارز");
        currencySheet.Cell(1, 1).Value = "ارز"; currencySheet.Cell(1, 2).Value = "مجموع اعلام‌شده"; currencySheet.Cell(1, 3).Value = "مجموع پذیرفته‌شده";
        for (var i = 0; i < PriceValueByCurrency.Count; i++)
        {
            currencySheet.Cell(i + 2, 1).Value = PriceValueByCurrency[i].CurrencyCode;
            currencySheet.Cell(i + 2, 2).Value = PriceValueByCurrency[i].QuotedAmount;
            currencySheet.Cell(i + 2, 3).Value = PriceValueByCurrency[i].AcceptedAmount;
        }
        foreach (var sheet in workbook.Worksheets)
        {
            sheet.Columns().AdjustToContents(1, 60);
            sheet.SheetView.FreezeRows(1);
            sheet.RangeUsed()?.SetAutoFilter();
        }
        using var output = new MemoryStream(); workbook.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SabaWorkPortal-SalesReport-{Days}Days-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }

}
