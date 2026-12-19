using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.UMIMOM;

[Authorize]
public sealed class MarketModel(PortalDbContext db, UmiMomDemandForecastService forecastService) : PageModel
{
    [BindProperty] public MarketInput Input { get; set; } = new();
    [BindProperty] public HistoryInput History { get; set; } = new();
    [BindProperty] public PriceInput Price { get; set; } = new();
    [BindProperty] public ForecastInput Forecast { get; set; } = new();
    public IReadOnlyList<UmiMomMarketIntelligence> Records { get; private set; } = [];
    public IReadOnlyList<UmiMomSalesHistory> HistoryRows { get; private set; } = [];
    public IReadOnlyList<UmiMomPriceObservation> PriceRows { get; private set; } = [];
    public UmiMomDemandForecastService.ForecastResult? ForecastResult { get; private set; }
    public string? Notice { get; private set; }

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
        public string ModelVersion { get; set; } = "";
    }

    public sealed class HistoryInput
    {
        public string ProductCode { get; set; } = "";
        public string MarketSegment { get; set; } = "";
        public string RegionCode { get; set; } = "";
        public string UnitCode { get; set; } = "";
        public string PeriodStartJalali { get; set; } = "";
        public string PeriodEndJalali { get; set; } = "";
        public decimal SoldQuantity { get; set; }
        public bool WasCapacityConstrained { get; set; }
        public decimal? NetUnitPrice { get; set; }
        public string CurrencyCode { get; set; } = "IRR";
        public decimal DataQualityScore { get; set; } = 0.5m;
        public string SourceName { get; set; } = "";
        public string SourceReference { get; set; } = "";
    }

    public sealed class PriceInput
    {
        public string ProductCode { get; set; } = "";
        public string GradeSpecification { get; set; } = "";
        public string GeographyCode { get; set; } = "";
        public string CurrencyCode { get; set; } = "IRR";
        public string ObservedOnJalali { get; set; } = "";
        public decimal ObservedUnitPrice { get; set; }
        public string DeliveryTerms { get; set; } = "";
        public string PaymentTerms { get; set; } = "";
        public decimal? VolumeQuantity { get; set; }
        public string UnitCode { get; set; } = "";
        public string SourceName { get; set; } = "";
        public string SourceReference { get; set; } = "";
    }

    public sealed class ForecastInput
    {
        public string ProductCode { get; set; } = "";
        public string MarketSegment { get; set; } = "";
        public string RegionCode { get; set; } = "";
        public string ProductName { get; set; } = "";
        public string UnitCode { get; set; } = "";
        public string CurrencyCode { get; set; } = "IRR";
        public string GradeSpecification { get; set; } = "";
        public string PriceBasis { get; set; } = "";
        public string PaymentTerms { get; set; } = "";
        public decimal ComparableVolumeQuantity { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        await LoadAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostRecordHistoryAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        NormalizeHistory();
        DateOnly start = default, end = default;
        var startValid = TryParseJalali(History.PeriodStartJalali, out start);
        var endValid = TryParseJalali(History.PeriodEndJalali, out end);
        if (!startValid || !endValid)
            ModelState.AddModelError(string.Empty, "دوره تاریخی را با تاریخ شمسی معتبر وارد کنید.");
        else if (!IsWholeJalaliMonth(start, end))
            ModelState.AddModelError(string.Empty, "برای مدل فعلی، هر رکورد باید یک ماه کامل شمسی را پوشش دهد.");
        if (History.SoldQuantity < 0 || History.NetUnitPrice is < 0)
            ModelState.AddModelError(string.Empty, "مقدار فروش و قیمت خالص نمی‌توانند منفی باشند.");
        if (History.DataQualityScore is < 0 or > 1)
            ModelState.AddModelError(string.Empty, "کیفیت داده باید بین صفر و یک باشد.");
        if (string.IsNullOrWhiteSpace(History.ProductCode) || string.IsNullOrWhiteSpace(History.MarketSegment) ||
            string.IsNullOrWhiteSpace(History.RegionCode) || string.IsNullOrWhiteSpace(History.UnitCode) ||
            string.IsNullOrWhiteSpace(History.SourceName) || History.CurrencyCode.Length != 3)
            ModelState.AddModelError(string.Empty, "کد محصول، بخش بازار، منطقه، واحد، ارز و منبع الزامی هستند.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, ct);
            return Page();
        }

        var duplicate = await db.UmiMomSalesHistoryRecords.AnyAsync(x => x.CompanyId == companyId &&
            x.ProductCode == History.ProductCode && x.MarketSegment == History.MarketSegment &&
            x.RegionCode == History.RegionCode && x.PeriodStart == start, ct);
        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "برای این محصول، بخش بازار، منطقه و ماه قبلاً داده تاریخی ثبت شده است.");
            await LoadAsync(companyId, ct);
            return Page();
        }

        db.UmiMomSalesHistoryRecords.Add(new UmiMomSalesHistory
        {
            CompanyId = companyId, ProductCode = History.ProductCode, MarketSegment = History.MarketSegment,
            RegionCode = History.RegionCode, UnitCode = History.UnitCode, PeriodStart = start, PeriodEnd = end,
            SoldQuantity = History.SoldQuantity, WasCapacityConstrained = History.WasCapacityConstrained,
            NetUnitPrice = History.NetUnitPrice, CurrencyCode = History.CurrencyCode,
            DataQualityScore = History.DataQualityScore, SourceName = History.SourceName,
            SourceReference = History.SourceReference, ImportedByUserId = db.CurrentUserId ?? ""
        });
        await db.SaveChangesAsync(ct);
        TempData["UmiMomMarketNotice"] = "داده تاریخی فروش ثبت شد. دوره‌های محدودشده با ظرفیت در برازش تقاضا کنار گذاشته می‌شوند.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRecordPriceAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        Price.ProductCode = (Price.ProductCode ?? "").Trim();
        Price.GradeSpecification = (Price.GradeSpecification ?? "").Trim();
        Price.GeographyCode = (Price.GeographyCode ?? "").Trim();
        Price.CurrencyCode = (Price.CurrencyCode ?? "").Trim().ToUpperInvariant();
        Price.DeliveryTerms = (Price.DeliveryTerms ?? "").Trim();
        Price.PaymentTerms = (Price.PaymentTerms ?? "").Trim();
        Price.UnitCode = (Price.UnitCode ?? "").Trim();
        Price.SourceName = (Price.SourceName ?? "").Trim();
        Price.SourceReference = (Price.SourceReference ?? "").Trim();
        if (!TryParseJalali(Price.ObservedOnJalali, out var observedOn))
            ModelState.AddModelError(string.Empty, "تاریخ مشاهده قیمت باید شمسی و معتبر باشد.");
        if (Price.ObservedUnitPrice <= 0 || Price.VolumeQuantity is <= 0)
            ModelState.AddModelError(string.Empty, "قیمت باید مثبت و حجم، در صورت ثبت، بزرگ‌تر از صفر باشد.");
        if (Price.CurrencyCode.Length != 3 || new[] { Price.ProductCode, Price.GradeSpecification,
            Price.GeographyCode, Price.DeliveryTerms, Price.PaymentTerms, Price.UnitCode, Price.SourceName }.Any(string.IsNullOrWhiteSpace))
            ModelState.AddModelError(string.Empty, "محصول، گرید، جغرافیا، ارز، شرایط تحویل و پرداخت، واحد و منبع الزامی هستند.");
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, ct);
            return Page();
        }
        db.UmiMomPriceObservations.Add(new UmiMomPriceObservation
        {
            CompanyId = companyId, ProductCode = Price.ProductCode, GradeSpecification = Price.GradeSpecification,
            GeographyCode = Price.GeographyCode, CurrencyCode = Price.CurrencyCode, ObservedOn = observedOn,
            ObservedUnitPrice = Price.ObservedUnitPrice, DeliveryTerms = Price.DeliveryTerms,
            PaymentTerms = Price.PaymentTerms, VolumeQuantity = Price.VolumeQuantity, UnitCode = Price.UnitCode,
            SourceName = Price.SourceName, SourceReference = Price.SourceReference,
            RecordedByUserId = db.CurrentUserId ?? ""
        });
        await db.SaveChangesAsync(ct);
        TempData["UmiMomMarketNotice"] = "مشاهده قیمت ثبت شد؛ مقایسه فقط با رکوردهای دارای گرید، جغرافیا، ارز و شرایط تجاری همسان معتبر است.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostForecastAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        Forecast.ProductCode = (Forecast.ProductCode ?? "").Trim();
        Forecast.MarketSegment = (Forecast.MarketSegment ?? "").Trim();
        Forecast.RegionCode = (Forecast.RegionCode ?? "").Trim();
        Forecast.ProductName = (Forecast.ProductName ?? "").Trim();
        Forecast.UnitCode = (Forecast.UnitCode ?? "").Trim();
        Forecast.CurrencyCode = (Forecast.CurrencyCode ?? "").Trim().ToUpperInvariant();
        Forecast.GradeSpecification = (Forecast.GradeSpecification ?? "").Trim();
        Forecast.PriceBasis = (Forecast.PriceBasis ?? "").Trim();
        Forecast.PaymentTerms = (Forecast.PaymentTerms ?? "").Trim();
        if (new[] { Forecast.ProductCode, Forecast.MarketSegment, Forecast.RegionCode, Forecast.ProductName,
            Forecast.UnitCode, Forecast.GradeSpecification, Forecast.PriceBasis, Forecast.PaymentTerms }.Any(string.IsNullOrWhiteSpace) || Forecast.CurrencyCode.Length != 3 || Forecast.ComparableVolumeQuantity <= 0)
            ModelState.AddModelError(string.Empty, "تمام مشخصات محصول، بخش بازار، منطقه، واحد، ارز و مبنای قیمت الزامی هستند.");

        var rows = await db.UmiMomSalesHistoryRecords.AsNoTracking().Where(x => x.CompanyId == companyId &&
            x.ProductCode == Forecast.ProductCode && x.MarketSegment == Forecast.MarketSegment &&
            x.RegionCode == Forecast.RegionCode && x.UnitCode == Forecast.UnitCode).OrderBy(x => x.PeriodStart).ToListAsync(ct);
        if (ModelState.IsValid)
        {
            try
            {
                var observations = rows.Select((x, i) => new UmiMomDemandForecastService.Observation(
                    i + 1, x.SoldQuantity, x.WasCapacityConstrained));
                ForecastResult = forecastService.Forecast(observations);
            }
            catch (ArgumentException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        }
        if (!ModelState.IsValid || ForecastResult is null)
        {
            await LoadAsync(companyId, ct);
            return Page();
        }
        if (rows.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "داده تاریخی برای این ترکیب محصول و بازار وجود ندارد.");
            await LoadAsync(companyId, ct);
            return Page();
        }

        var orderedHistory = rows.OrderBy(x => x.PeriodStart).ToArray();
        if (orderedHistory.Any(x => !IsWholeJalaliMonth(x.PeriodStart, x.PeriodEnd)) || orderedHistory.Zip(orderedHistory.Skip(1), (a,b) => a.PeriodEnd.AddDays(1) == b.PeriodStart).Any(x => !x))
        {
            ModelState.AddModelError(string.Empty, "Historical data must contain complete, consecutive Jalali months.");
            await LoadAsync(companyId, ct); return Page();
        }
        var nextStart = orderedHistory[^1].PeriodEnd.AddDays(1);
        var nextEnd = EndOfJalaliMonth(nextStart);
        var qualityRows = rows.Where(x => !x.WasCapacityConstrained).ToArray();
        var quality = qualityRows.Average(x => x.DataQualityScore);
        var duplicate = await db.UmiMomMarketIntelligenceRecords.AnyAsync(x => x.CompanyId == companyId &&
            x.ProductCode == Forecast.ProductCode && x.MarketSegment == Forecast.MarketSegment &&
            x.PeriodStart == nextStart && x.ModelVersion == ForecastResult.ModelVersion && x.ScenarioCode == "BASE", ct);
        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "برای دوره بعد و همین نسخه مدل، پیش‌بینی قبلاً ثبت شده است.");
            await LoadAsync(companyId, ct);
            return Page();
        }
        var matchingPrices = await db.UmiMomPriceObservations.AsNoTracking().Where(x => x.CompanyId == companyId &&
            x.ProductCode == Forecast.ProductCode && x.CurrencyCode == Forecast.CurrencyCode &&
            x.UnitCode == Forecast.UnitCode && x.GeographyCode == Forecast.RegionCode &&
            x.GradeSpecification == Forecast.GradeSpecification && x.DeliveryTerms == Forecast.PriceBasis && x.PaymentTerms == Forecast.PaymentTerms && x.VolumeQuantity == Forecast.ComparableVolumeQuantity).OrderByDescending(x => x.ObservedOn).Take(20).ToListAsync(ct);
        var orderedPrices = matchingPrices.Select(x => x.ObservedUnitPrice).OrderBy(x => x).ToArray();
        decimal? medianPrice = orderedPrices.Length == 0 ? null : orderedPrices.Length % 2 == 1
            ? orderedPrices[orderedPrices.Length / 2]
            : (orderedPrices[orderedPrices.Length / 2 - 1] + orderedPrices[orderedPrices.Length / 2]) / 2m;
        db.UmiMomMarketIntelligenceRecords.Add(new UmiMomMarketIntelligence
        {
            CompanyId = companyId, ProductCode = Forecast.ProductCode, ProductName = Forecast.ProductName,
            MarketSegment = Forecast.MarketSegment, RegionCode = Forecast.RegionCode, UnitCode = Forecast.UnitCode,
            ScenarioCode = "BASE", PriceBasis = Forecast.PriceBasis, PeriodStart = nextStart, PeriodEnd = nextEnd,
            ForecastQuantity = ForecastResult.ForecastQuantity, LowerQuantity = ForecastResult.LowerQuantity,
            UpperQuantity = ForecastResult.UpperQuantity, ExpectedNetPrice = medianPrice,
            CurrencyCode = Forecast.CurrencyCode, DataQualityScore = quality, SourceName = "UMI-MOM rolling-origin backtest",
            SourceReference = $"History records {rows.Count}; comparable prices {matchingPrices.Count}", ModelVersion = ForecastResult.ModelVersion,
            ConfidenceLevel = null, ForecastMae = ForecastResult.Mae, ForecastRmse = ForecastResult.Rmse,
            ForecastWape = ForecastResult.Wape, ForecastBias = ForecastResult.Bias,
            TrainingObservationCount = ForecastResult.TrainingObservations, BacktestObservationCount = ForecastResult.BacktestObservations,
            TrainingDataSnapshotHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("|", orderedHistory.Select(x => $"{x.Id}:{x.PeriodStart:O}:{x.SoldQuantity}:{x.WasCapacityConstrained}:{x.DataQualityScore}")) + "||PRICE||" + string.Join("|", matchingPrices.Select(x => $"{x.Id}:{x.ObservedOn:O}:{x.ObservedUnitPrice}:{x.VolumeQuantity}:{x.GradeSpecification}:{x.GeographyCode}:{x.CurrencyCode}:{x.DeliveryTerms}:{x.PaymentTerms}"))))),
            CreatedByUserId = db.CurrentUserId ?? "", ObservedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["UmiMomMarketNotice"] = $"پیش‌بینی یک‌دوره‌ای با مدل {ForecastResult.SelectedMethod} پس از آزمون زمانی ثبت شد. این خروجی پیش‌بینی است، نه تقاضای قطعی یا سفارش.";
        return RedirectToPage();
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
        DateOnly periodStart = default, periodEnd = default;
        var periodStartValid = TryParseJalali(Input.PeriodStartJalali, out periodStart);
        var periodEndValid = TryParseJalali(Input.PeriodEndJalali, out periodEnd);
        if (!periodStartValid || !periodEndValid)
            ModelState.AddModelError(string.Empty, "تاریخ شروع و پایان دوره را به شمسی وارد کنید.");
        else if (periodEnd < periodStart) ModelState.AddModelError(string.Empty, "پایان دوره نمی‌تواند قبل از شروع باشد.");
        if (Input.ScenarioCode is not ("BASE" or "LOW" or "HIGH" or "STRESS")) ModelState.AddModelError(string.Empty, "سناریو معتبر نیست.");
        if (Input.LowerQuantity < 0 || Input.ForecastQuantity < Input.LowerQuantity || Input.UpperQuantity < Input.ForecastQuantity)
            ModelState.AddModelError(string.Empty, "بازه تقاضا معتبر نیست.");
        if (Input.DataQualityScore is < 0 or > 1 || Input.ConfidenceLevel is < 0 or > 1 || Input.ExpectedNetPrice is < 0)
            ModelState.AddModelError(string.Empty, "کیفیت داده، سطح اطمینان یا قیمت معتبر نیست.");
        if (new[] { Input.ProductCode, Input.ProductName, Input.MarketSegment, Input.RegionCode, Input.UnitCode,
            Input.PriceBasis, Input.SourceName, Input.ModelVersion }.Any(string.IsNullOrWhiteSpace) || Input.CurrencyCode.Length != 3)
            ModelState.AddModelError(string.Empty, "فیلدهای اصلی برآورد بازار الزامی هستند.");
        if (!ModelState.IsValid) { await LoadAsync(companyId, ct); return Page(); }
        var duplicate = await db.UmiMomMarketIntelligenceRecords.AnyAsync(x => x.CompanyId == companyId &&
            x.ProductCode == Input.ProductCode && x.MarketSegment == Input.MarketSegment &&
            x.PeriodStart == periodStart && x.ModelVersion == Input.ModelVersion && x.ScenarioCode == Input.ScenarioCode, ct);
        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "این برآورد با همین نسخه و سناریو قبلاً ثبت شده است.");
            await LoadAsync(companyId, ct); return Page();
        }
        db.UmiMomMarketIntelligenceRecords.Add(new UmiMomMarketIntelligence
        {
            CompanyId = companyId, ProductCode = Input.ProductCode, ProductName = Input.ProductName,
            MarketSegment = Input.MarketSegment, RegionCode = Input.RegionCode, UnitCode = Input.UnitCode,
            ScenarioCode = Input.ScenarioCode, PriceBasis = Input.PriceBasis, PeriodStart = periodStart,
            PeriodEnd = periodEnd, ForecastQuantity = Input.ForecastQuantity, LowerQuantity = Input.LowerQuantity,
            UpperQuantity = Input.UpperQuantity, ExpectedNetPrice = Input.ExpectedNetPrice, CurrencyCode = Input.CurrencyCode,
            DataQualityScore = Input.DataQualityScore, ConfidenceLevel = Input.ConfidenceLevel, SourceName = Input.SourceName,
            SourceReference = Input.SourceReference, ModelVersion = Input.ModelVersion,
            ObservedAtUtc = DateTime.UtcNow, CreatedAtUtc = DateTime.UtcNow, CreatedByUserId = db.CurrentUserId ?? ""
        });
        await db.SaveChangesAsync(ct);
        TempData["UmiMomMarketNotice"] = "برآورد مستند بازار ثبت شد.";
        return RedirectToPage();
    }

    private void NormalizeHistory()
    {
        History.ProductCode = (History.ProductCode ?? "").Trim();
        History.MarketSegment = (History.MarketSegment ?? "").Trim();
        History.RegionCode = (History.RegionCode ?? "").Trim();
        History.UnitCode = (History.UnitCode ?? "").Trim();
        History.CurrencyCode = (History.CurrencyCode ?? "").Trim().ToUpperInvariant();
        History.SourceName = (History.SourceName ?? "").Trim();
        History.SourceReference = (History.SourceReference ?? "").Trim();
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        Notice = TempData["UmiMomMarketNotice"] as string;
        Records = await db.UmiMomMarketIntelligenceRecords.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.ObservedAtUtc).Take(100).ToListAsync(ct);
        HistoryRows = await db.UmiMomSalesHistoryRecords.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.PeriodStart).Take(100).ToListAsync(ct);
        PriceRows = await db.UmiMomPriceObservations.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.ObservedOn).Take(100).ToListAsync(ct);
    }

    public static bool IsWholeJalaliMonth(DateOnly start, DateOnly end)
    {
        var calendar = new PersianCalendar();
        var value = start.ToDateTime(TimeOnly.MinValue);
        if (calendar.GetDayOfMonth(value) != 1) return false;
        var lastDay = calendar.GetDaysInMonth(calendar.GetYear(value), calendar.GetMonth(value));
        return end == DateOnly.FromDateTime(calendar.ToDateTime(calendar.GetYear(value), calendar.GetMonth(value), lastDay, 0, 0, 0, 0));
    }
    private static DateOnly EndOfJalaliMonth(DateOnly start)
    {
        var calendar = new PersianCalendar(); var value = start.ToDateTime(TimeOnly.MinValue);
        return DateOnly.FromDateTime(calendar.ToDateTime(calendar.GetYear(value), calendar.GetMonth(value), calendar.GetDaysInMonth(calendar.GetYear(value), calendar.GetMonth(value)), 0, 0, 0, 0));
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
        if (parts.Length != 3 || !int.TryParse(parts[0], out var year) || !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var day)) return false;
        try { date = DateOnly.FromDateTime(new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0)); return true; }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    public static string FormatJalali(DateOnly date)
    {
        var calendar = new PersianCalendar();
        var value = date.ToDateTime(TimeOnly.MinValue);
        return $"{calendar.GetYear(value):0000}/{calendar.GetMonth(value):00}/{calendar.GetDayOfMonth(value):00}";
    }
}
