using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.UMIMOM;

[Authorize]
public sealed class MarketModel(PortalDbContext db) : PageModel
{
    [BindProperty] public MarketInput Input { get; set; } = new();
    public IReadOnlyList<UmiMomMarketIntelligence> Records { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed class MarketInput
    {
        public string ProductCode { get; set; } = "";
        public string ProductName { get; set; } = "";
        public string MarketSegment { get; set; } = "";
        public string RegionCode { get; set; } = "";
        public string UnitCode { get; set; } = "";
        public string ScenarioCode { get; set; } = "BASE";
        public string PriceBasis { get; set; } = "";
        public string PeriodStartJalali { get; set; } = "";
        public string PeriodEndJalali { get; set; } = "";
        public decimal ForecastQuantity { get; set; }
        public decimal LowerQuantity { get; set; }
        public decimal UpperQuantity { get; set; }
        public decimal? ExpectedNetPrice { get; set; }
        public string CurrencyCode { get; set; } = "IRR";
        public decimal DataQualityScore { get; set; } = 0.5m;
        public decimal? ConfidenceLevel { get; set; }
        public string SourceName { get; set; } = "";
        public string SourceReference { get; set; } = "";
        public string ModelVersion { get; set; } = "UMI-MOM-MKT-0.1";
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        await LoadAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();

        Input.ProductCode = (Input.ProductCode ?? "").Trim();
        Input.ProductName = (Input.ProductName ?? "").Trim();
        Input.MarketSegment = (Input.MarketSegment ?? "").Trim();
        Input.RegionCode = (Input.RegionCode ?? "").Trim();
        Input.UnitCode = (Input.UnitCode ?? "").Trim();
        Input.ScenarioCode = (Input.ScenarioCode ?? "").Trim().ToUpperInvariant();
        Input.PriceBasis = (Input.PriceBasis ?? "").Trim();
        Input.CurrencyCode = (Input.CurrencyCode ?? "").Trim().ToUpperInvariant();
        Input.SourceName = (Input.SourceName ?? "").Trim();
        Input.SourceReference = (Input.SourceReference ?? "").Trim();
        Input.ModelVersion = (Input.ModelVersion ?? "").Trim();

        if (!TryParseJalali(Input.PeriodStartJalali, out var periodStart))
            ModelState.AddModelError("Input.PeriodStartJalali", "تاریخ شروع دوره را به شمسی و به شکل ۱۴۰۵/۰۱/۰۱ وارد کنید.");
        if (!TryParseJalali(Input.PeriodEndJalali, out var periodEnd))
            ModelState.AddModelError("Input.PeriodEndJalali", "تاریخ پایان دوره معتبر نیست.");
        if (ModelState.IsValid && periodEnd < periodStart)
            ModelState.AddModelError("Input.PeriodEndJalali", "پایان دوره نمی‌تواند قبل از شروع آن باشد.");
        if (Input.ScenarioCode is not ("BASE" or "LOW" or "HIGH" or "STRESS"))
            ModelState.AddModelError("Input.ScenarioCode", "سناریو معتبر نیست.");
        if (Input.LowerQuantity < 0 || Input.ForecastQuantity < Input.LowerQuantity || Input.UpperQuantity < Input.ForecastQuantity)
            ModelState.AddModelError("Input.UpperQuantity", "بازه تقاضا باید به ترتیب حد پایین، پیش‌بینی و حد بالا باشد.");
        if (Input.DataQualityScore is < 0 or > 1)
            ModelState.AddModelError("Input.DataQualityScore", "کیفیت داده باید بین صفر و یک باشد.");
        if (Input.ExpectedNetPrice is < 0) ModelState.AddModelError("Input.ExpectedNetPrice", "\u0642\u06cc\u0645\u062a \u062e\u0627\u0644\u0635 \u0646\u0645\u06cc\u200c\u062a\u0648\u0627\u0646\u062f \u0645\u0646\u0641\u06cc \u0628\u0627\u0634\u062f.");
        if (Input.ConfidenceLevel is < 0 or > 1)
            ModelState.AddModelError("Input.ConfidenceLevel", "سطح اطمینان باید بین صفر و یک باشد.");
        if (string.IsNullOrWhiteSpace(Input.ProductCode) || string.IsNullOrWhiteSpace(Input.ProductName) ||
            string.IsNullOrWhiteSpace(Input.MarketSegment) || string.IsNullOrWhiteSpace(Input.RegionCode) ||
            string.IsNullOrWhiteSpace(Input.UnitCode) || string.IsNullOrWhiteSpace(Input.PriceBasis) ||
            string.IsNullOrWhiteSpace(Input.SourceName) || string.IsNullOrWhiteSpace(Input.ModelVersion))
            ModelState.AddModelError(string.Empty, "فیلدهای شناسه محصول، نام محصول، بخش بازار، منطقه، واحد، مبنای قیمت، منبع و نسخه مدل الزامی هستند.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, ct);
            return Page();
        }

        var duplicate = await db.UmiMomMarketIntelligenceRecords.AnyAsync(x =>
            x.CompanyId == companyId && x.ProductCode == Input.ProductCode &&
            x.MarketSegment == Input.MarketSegment && x.PeriodStart == periodStart &&
            x.ModelVersion == Input.ModelVersion && x.ScenarioCode == Input.ScenarioCode, ct);
        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "برای این محصول، بخش بازار، دوره، نسخه مدل و سناریو قبلاً رکورد ثبت شده است.");
            await LoadAsync(companyId, ct);
            return Page();
        }

        db.UmiMomMarketIntelligenceRecords.Add(new UmiMomMarketIntelligence
        {
            CompanyId = companyId,
            ProductCode = Input.ProductCode,
            ProductName = Input.ProductName,
            MarketSegment = Input.MarketSegment,
            RegionCode = Input.RegionCode,
            UnitCode = Input.UnitCode,
            ScenarioCode = Input.ScenarioCode,
            PriceBasis = Input.PriceBasis,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            ForecastQuantity = Input.ForecastQuantity,
            LowerQuantity = Input.LowerQuantity,
            UpperQuantity = Input.UpperQuantity,
            ExpectedNetPrice = Input.ExpectedNetPrice,
            CurrencyCode = Input.CurrencyCode,
            DataQualityScore = Input.DataQualityScore,
            ConfidenceLevel = Input.ConfidenceLevel,
            SourceName = Input.SourceName,
            SourceReference = Input.SourceReference,
            ModelVersion = Input.ModelVersion,
            ObservedAtUtc = DateTime.UtcNow,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = db.CurrentUserId ?? ""
        });
        await db.SaveChangesAsync(ct);
        TempData["UmiMomMarketNotice"] = "داده بازار با موفقیت ثبت شد؛ هیچ امتیاز یا تصمیم خودکاری بدون مدل مصوب تولید نشده است.";
        return RedirectToPage();
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        Notice = TempData["UmiMomMarketNotice"] as string;
        Records = await db.UmiMomMarketIntelligenceRecords.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.ObservedAtUtc)
            .Take(100).ToListAsync(ct);
    }

    public static bool TryParseJalali(string? value, out DateOnly date)
    {
        date = default;
        var normalized = (value ?? "").Trim()
            .Replace('۰','0').Replace('۱','1').Replace('۲','2').Replace('۳','3').Replace('۴','4')
            .Replace('۵','5').Replace('۶','6').Replace('۷','7').Replace('۸','8').Replace('۹','9')
            .Replace('٠','0').Replace('١','1').Replace('٢','2').Replace('٣','3').Replace('٤','4')
            .Replace('٥','5').Replace('٦','6').Replace('٧','7').Replace('٨','8').Replace('٩','9');
        var parts = normalized.Split(new[] { '/', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var year) ||
            !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var day)) return false;
        try
        {
            date = DateOnly.FromDateTime(new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0));
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    public static string FormatJalali(DateOnly date)
    {
        var calendar = new PersianCalendar();
        var value = date.ToDateTime(TimeOnly.MinValue);
        return $"{calendar.GetYear(value):0000}/{calendar.GetMonth(value):00}/{calendar.GetDayOfMonth(value):00}";
    }
}
