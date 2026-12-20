using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class MarketSalesObservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ProductCode { get; set; } = "";
    public string MarketSegment { get; set; } = "";
    public string RegionCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public int PeriodNumber { get; set; }
    public decimal SoldQuantity { get; set; }
    public bool CapacityConstrained { get; set; }
    public decimal DataQualityScore { get; set; }
    public string SourceName { get; set; } = "";
    public string SourceReference { get; set; } = "";
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MarketPriceObservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ProductCode { get; set; } = "";
    public string GradeSpecification { get; set; } = "";
    public string GeographyCode { get; set; } = "";
    public string CurrencyCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public DateOnly ObservedOn { get; set; }
    public decimal ObservedUnitPrice { get; set; }
    public string DeliveryTerms { get; set; } = "";
    public string PaymentTerms { get; set; } = "";
    public decimal? VolumeQuantity { get; set; }
    public string SourceName { get; set; } = "";
    public string SourceReference { get; set; } = "";
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MarketForecastRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ProductCode { get; set; } = "";
    public string MarketSegment { get; set; } = "";
    public string RegionCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public int ForecastPeriodNumber { get; set; }
    public string SelectedMethod { get; set; } = "";
    public decimal ForecastQuantity { get; set; }
    public decimal LowerQuantity { get; set; }
    public decimal UpperQuantity { get; set; }
    public decimal Mae { get; set; }
    public decimal Rmse { get; set; }
    public decimal Wape { get; set; }
    public decimal Bias { get; set; }
    public int TrainingObservations { get; set; }
    public int BacktestObservations { get; set; }
    public string ModelVersion { get; set; } = "";
    public string SnapshotHash { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string IntervalType { get; set; } = "MAE_BASELINE_BAND_NOT_CALIBRATED";
}

public sealed class MarketSalesConfiguration : IEntityTypeConfiguration<MarketSalesObservation>
{
    public void Configure(EntityTypeBuilder<MarketSalesObservation> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProductCode, x.MarketSegment, x.RegionCode, x.UnitCode, x.PeriodNumber }).IsUnique();
        b.Property(x => x.ProductCode).HasMaxLength(80).IsRequired();
        b.Property(x => x.MarketSegment).HasMaxLength(120).IsRequired();
        b.Property(x => x.RegionCode).HasMaxLength(40).IsRequired();
        b.Property(x => x.UnitCode).HasMaxLength(40).IsRequired();
        b.Property(x => x.SoldQuantity).HasPrecision(20, 4);
        b.Property(x => x.DataQualityScore).HasPrecision(9, 6);
        b.Property(x => x.SourceName).HasMaxLength(120).IsRequired();
        b.Property(x => x.SourceReference).HasMaxLength(500).IsRequired();
        b.ToTable(t => t.HasCheckConstraint("CK_MarketSales_Period", "[PeriodNumber] >= 1"));
    }
}

public sealed class MarketPriceConfiguration : IEntityTypeConfiguration<MarketPriceObservation>
{
    public void Configure(EntityTypeBuilder<MarketPriceObservation> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProductCode, x.GradeSpecification, x.GeographyCode, x.CurrencyCode, x.UnitCode, x.DeliveryTerms, x.PaymentTerms, x.ObservedOn });
        b.Property(x => x.ProductCode).HasMaxLength(80).IsRequired();
        b.Property(x => x.GradeSpecification).HasMaxLength(120).IsRequired();
        b.Property(x => x.GeographyCode).HasMaxLength(40).IsRequired();
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.UnitCode).HasMaxLength(40).IsRequired();
        b.Property(x => x.ObservedUnitPrice).HasPrecision(20, 4);
        b.Property(x => x.VolumeQuantity).HasPrecision(20, 4);
        b.Property(x => x.DeliveryTerms).HasMaxLength(120).IsRequired();
        b.Property(x => x.PaymentTerms).HasMaxLength(120).IsRequired();
        b.Property(x => x.SourceName).HasMaxLength(120).IsRequired();
        b.Property(x => x.SourceReference).HasMaxLength(500).IsRequired();
    }
}

public sealed class MarketForecastConfiguration : IEntityTypeConfiguration<MarketForecastRun>
{
    public void Configure(EntityTypeBuilder<MarketForecastRun> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProductCode, x.MarketSegment, x.RegionCode, x.UnitCode, x.ForecastPeriodNumber, x.CreatedAtUtc });
        b.Property(x => x.ProductCode).HasMaxLength(80).IsRequired();
        b.Property(x => x.MarketSegment).HasMaxLength(120).IsRequired();
        b.Property(x => x.RegionCode).HasMaxLength(40).IsRequired();
        b.Property(x => x.UnitCode).HasMaxLength(40).IsRequired();
        foreach (var n in new[] { nameof(MarketForecastRun.ForecastQuantity), nameof(MarketForecastRun.LowerQuantity),
            nameof(MarketForecastRun.UpperQuantity), nameof(MarketForecastRun.Mae), nameof(MarketForecastRun.Rmse),
            nameof(MarketForecastRun.Wape), nameof(MarketForecastRun.Bias) })
            b.Property<decimal>(n).HasPrecision(20, 6);
        b.Property(x => x.SelectedMethod).HasMaxLength(40).IsRequired();
        b.Property(x => x.ModelVersion).HasMaxLength(100).IsRequired();
        b.Property(x => x.SnapshotHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.IntervalType).HasMaxLength(80).IsRequired();
    }
}

public sealed record MarketSalesCreateRequest(string? ProductCode, string? MarketSegment, string? RegionCode,
    string? UnitCode, int PeriodNumber, decimal? SoldQuantity, bool? CapacityConstrained,
    decimal? DataQualityScore, string? SourceName, string? SourceReference);
public sealed record MarketPriceCreateRequest(string? ProductCode, string? GradeSpecification, string? GeographyCode,
    string? CurrencyCode, string? UnitCode, string? ObservedOnJalali, decimal? ObservedUnitPrice,
    string? DeliveryTerms, string? PaymentTerms, decimal? VolumeQuantity, string? SourceName, string? SourceReference);
public sealed record MarketForecastRequest(string? ProductCode, string? MarketSegment, string? RegionCode, string? UnitCode);
public sealed record MarketDemandForecastResult(string SelectedMethod, int ForecastPeriodNumber,
    decimal ForecastQuantity, decimal LowerQuantity, decimal UpperQuantity, decimal Mae, decimal Rmse,
    decimal Wape, decimal Bias, int TrainingObservations, int BacktestObservations, string ModelVersion);

public sealed class MarketDemandForecastService
{
    public enum BaselineMethod { Naive, MovingAverage3, SeasonalNaive12 }
    public sealed record Observation(int PeriodNumber, decimal Quantity, bool CapacityConstrained);

    public MarketDemandForecastResult Forecast(IEnumerable<Observation> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var all = source.OrderBy(x => x.PeriodNumber).ToArray();
        if (all.Length < 4) throw new ArgumentException("At least four historical periods are required.", nameof(source));
        if (all.Any(x => x.PeriodNumber < 1 || x.Quantity < 0))
            throw new ArgumentOutOfRangeException(nameof(source), "Period number and demand must be valid.");
        if (all.Select(x => x.PeriodNumber).Distinct().Count() != all.Length)
            throw new ArgumentException("Historical period numbers must be unique.", nameof(source));
        if (all.Zip(all.Skip(1), (a, b) => b.PeriodNumber == a.PeriodNumber + 1).Any(x => !x))
            throw new ArgumentException("Historical periods must be consecutive and gap-free.", nameof(source));
        var usableCount = all.Count(x => !x.CapacityConstrained);
        if (usableCount < 4) throw new ArgumentException("At least four unconstrained demand observations are required.", nameof(source));

        var candidates = new List<(BaselineMethod Method, List<decimal> Actual, List<decimal> Predicted)>();
        foreach (var method in new[] { BaselineMethod.Naive, BaselineMethod.MovingAverage3, BaselineMethod.SeasonalNaive12 })
        {
            var actual = new List<decimal>(); var predicted = new List<decimal>();
            for (var i = 1; i < all.Length; i++)
            {
                if (all[i].CapacityConstrained) continue;
                var forecast = Predict(all.Take(i).ToArray(), all[i].PeriodNumber, method);
                if (forecast is null) continue;
                actual.Add(all[i].Quantity); predicted.Add(forecast.Value);
            }
            if (actual.Count > 0) candidates.Add((method, actual, predicted));
        }
        if (candidates.Count == 0) throw new ArgumentException("There is insufficient history for rolling-origin backtesting.", nameof(source));
        var selected = candidates.OrderBy(x => Metrics(x.Actual, x.Predicted).Wape)
            .ThenBy(x => Metrics(x.Actual, x.Predicted).Mae).First();
        var finalForecast = Predict(all, all[^1].PeriodNumber + 1, selected.Method)
            ?? throw new InvalidOperationException("The selected baseline could not produce the next-period forecast.");
        var metrics = Metrics(selected.Actual, selected.Predicted);
        var lower = Math.Max(0m, finalForecast - metrics.Mae); var upper = finalForecast + metrics.Mae;
        return new(selected.Method.ToString(), all[^1].PeriodNumber + 1, decimal.Round(finalForecast, 4),
            decimal.Round(lower, 4), decimal.Round(upper, 4), decimal.Round(metrics.Mae, 4),
            decimal.Round(metrics.Rmse, 4), decimal.Round(metrics.Wape, 6), decimal.Round(metrics.Bias, 6),
            usableCount, selected.Actual.Count, $"UMI-MOM-BASELINE-{selected.Method}-0.2");
    }

    private static decimal? Predict(IReadOnlyList<Observation> history, int targetPeriod, BaselineMethod method)
    {
        var usable = history.Where(x => !x.CapacityConstrained).OrderBy(x => x.PeriodNumber).ToArray();
        var lastThreeCalendarPeriods = history.Where(x => x.PeriodNumber >= targetPeriod - 3 &&
            x.PeriodNumber < targetPeriod && !x.CapacityConstrained).ToArray();
        return method switch
        {
            BaselineMethod.Naive when usable.Length >= 1 => usable[^1].Quantity,
            BaselineMethod.MovingAverage3 when lastThreeCalendarPeriods.Length == 3 => lastThreeCalendarPeriods.Average(x => x.Quantity),
            BaselineMethod.SeasonalNaive12 when usable.Any(x => x.PeriodNumber == targetPeriod - 12) =>
                usable.Single(x => x.PeriodNumber == targetPeriod - 12).Quantity,
            _ => null
        };
    }

    private static (decimal Mae, decimal Rmse, decimal Wape, decimal Bias) Metrics(IReadOnlyList<decimal> actual, IReadOnlyList<decimal> predicted)
    {
        var errors = actual.Zip(predicted, (a, p) => p - a).ToArray();
        var mae = errors.Average(x => Math.Abs(x));
        var rmse = (decimal)Math.Sqrt((double)errors.Average(x => x * x));
        var denominator = actual.Sum(x => Math.Abs(x));
        var wape = denominator == 0 ? (errors.All(x => x == 0) ? 0m : 1m) : errors.Sum(x => Math.Abs(x)) / denominator;
        var bias = actual.Sum() == 0 ? 0m : errors.Sum() / actual.Sum();
        return (mae, rmse, wape, bias);
    }
}

public static class MarketIntelligenceEndpoints
{
    public static IEndpointRouteBuilder MapMarketIntelligenceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/umi-mom/market/sales-history", async (string? productCode, string? marketSegment,
            string? regionCode, string? unitCode, UmiMomDbContext db, CancellationToken ct) =>
        {
            var q = db.Set<MarketSalesObservation>().AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(productCode)) q = q.Where(x => x.ProductCode == productCode);
            if (!string.IsNullOrWhiteSpace(marketSegment)) q = q.Where(x => x.MarketSegment == marketSegment);
            if (!string.IsNullOrWhiteSpace(regionCode)) q = q.Where(x => x.RegionCode == regionCode);
            if (!string.IsNullOrWhiteSpace(unitCode)) q = q.Where(x => x.UnitCode == unitCode);
            return Results.Ok(await q.OrderBy(x => x.PeriodNumber).ToListAsync(ct));
        });

        endpoints.MapPost("/api/umi-mom/market/sales-history", async (MarketSalesCreateRequest r, UmiMomDbContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.ProductCode) || string.IsNullOrWhiteSpace(r.MarketSegment) ||
                string.IsNullOrWhiteSpace(r.RegionCode) || string.IsNullOrWhiteSpace(r.UnitCode) ||
                r.PeriodNumber < 1 || r.SoldQuantity is null or < 0m || r.CapacityConstrained is null ||
                r.DataQualityScore is null or < 0m or > 1m || string.IsNullOrWhiteSpace(r.SourceName) ||
                string.IsNullOrWhiteSpace(r.SourceReference))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["salesHistory"] = ["همه فیلدهای تاریخچه فروش، محدودیت ظرفیت، کیفیت داده و منبع باید معتبر و صریح باشند."] });
            var item = new MarketSalesObservation { ProductCode = r.ProductCode.Trim(), MarketSegment = r.MarketSegment.Trim(),
                RegionCode = r.RegionCode.Trim(), UnitCode = r.UnitCode.Trim(), PeriodNumber = r.PeriodNumber,
                SoldQuantity = r.SoldQuantity.Value, CapacityConstrained = r.CapacityConstrained.Value,
                DataQualityScore = r.DataQualityScore.Value, SourceName = r.SourceName.Trim(), SourceReference = r.SourceReference.Trim() };
            if (await db.Set<MarketSalesObservation>().AnyAsync(x => x.ProductCode == item.ProductCode &&
                x.MarketSegment == item.MarketSegment && x.RegionCode == item.RegionCode && x.UnitCode == item.UnitCode &&
                x.PeriodNumber == item.PeriodNumber, ct)) return Results.Conflict(new { error = "sales_period_exists" });
            db.Add(item); await db.SaveChangesAsync(ct);
            return Results.Created($"/api/umi-mom/market/sales-history/{item.Id}", item);
        });

        endpoints.MapPost("/api/umi-mom/market/price-observations", async (MarketPriceCreateRequest r, UmiMomDbContext db, CancellationToken ct) =>
        {
            var validJalaliDate = TryParseJalaliDate(r.ObservedOnJalali, out var observedOn);
            if (string.IsNullOrWhiteSpace(r.ProductCode) || string.IsNullOrWhiteSpace(r.GradeSpecification) ||
                string.IsNullOrWhiteSpace(r.GeographyCode) || string.IsNullOrWhiteSpace(r.CurrencyCode) || r.CurrencyCode.Trim().Length != 3 ||
                string.IsNullOrWhiteSpace(r.UnitCode) || !validJalaliDate || r.ObservedUnitPrice is null or < 0m ||
                string.IsNullOrWhiteSpace(r.DeliveryTerms) || string.IsNullOrWhiteSpace(r.PaymentTerms) ||
                r.VolumeQuantity is < 0m || string.IsNullOrWhiteSpace(r.SourceName) || string.IsNullOrWhiteSpace(r.SourceReference))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["priceObservation"] = ["Ù‚ÛŒÙ…Øª Ø¨Ø§ÛŒØ¯ Ø¨Ø§ Ú¯Ø±ÛŒØ¯ØŒ Ù…Ù†Ø·Ù‚Ù‡ØŒ Ø§Ø±Ø²ØŒ ÙˆØ§Ø­Ø¯ØŒ ØªØ§Ø±ÛŒØ® Ø´Ù…Ø³ÛŒØŒ Ø´Ø±Ø§ÛŒØ· ØªØ­ÙˆÛŒÙ„ Ùˆ Ù¾Ø±Ø¯Ø§Ø®Øª Ùˆ Ù…Ù†Ø¨Ø¹ Ø«Ø¨Øª Ø´ÙˆØ¯."] });
            var item = new MarketPriceObservation { ProductCode = r.ProductCode.Trim(), GradeSpecification = r.GradeSpecification.Trim(),
                GeographyCode = r.GeographyCode.Trim(), CurrencyCode = r.CurrencyCode.Trim().ToUpperInvariant(),
                UnitCode = r.UnitCode.Trim(), ObservedOn = observedOn, ObservedUnitPrice = r.ObservedUnitPrice.Value,
                DeliveryTerms = r.DeliveryTerms.Trim(), PaymentTerms = r.PaymentTerms.Trim(), VolumeQuantity = r.VolumeQuantity,
                SourceName = r.SourceName.Trim(), SourceReference = r.SourceReference.Trim() };
            db.Add(item); await db.SaveChangesAsync(ct);
            return Results.Created($"/api/umi-mom/market/price-observations/{item.Id}",
                new { item.Id, item.ProductCode, observedOnJalali = FormatJalaliDate(item.ObservedOn), item.ObservedUnitPrice, item.CurrencyCode, item.UnitCode });
        });
        endpoints.MapGet("/api/umi-mom/market/price-benchmark", async (string productCode, string gradeSpecification,
            string geographyCode, string currencyCode, string unitCode, string deliveryTerms, string paymentTerms,
            UmiMomDbContext db, CancellationToken ct) =>
        {
            if (new[] { productCode, gradeSpecification, geographyCode, currencyCode, unitCode, deliveryTerms, paymentTerms }.Any(string.IsNullOrWhiteSpace))
                return Results.BadRequest(new { error = "all_comparability_dimensions_required" });
            var matches = await db.Set<MarketPriceObservation>().AsNoTracking().Where(x =>
                x.ProductCode == productCode && x.GradeSpecification == gradeSpecification && x.GeographyCode == geographyCode &&
                x.CurrencyCode == currencyCode && x.UnitCode == unitCode && x.DeliveryTerms == deliveryTerms &&
                x.PaymentTerms == paymentTerms).OrderBy(x => x.ObservedOn).ToListAsync(ct);
            if (matches.Count == 0) return Results.UnprocessableEntity(new { error = "no_comparable_price_observations" });
            var sorted = matches.Select(x => x.ObservedUnitPrice).OrderBy(x => x).ToArray();
            var median = sorted.Length % 2 == 1 ? sorted[sorted.Length / 2] : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2m;
            return Results.Ok(new { productCode, gradeSpecification, geographyCode, currencyCode, unitCode,
                deliveryTerms, paymentTerms, observationCount = sorted.Length, medianUnitPrice = median,
                firstObservedOnJalali = FormatJalaliDate(matches[0].ObservedOn), lastObservedOnJalali = FormatJalaliDate(matches[^1].ObservedOn),
                sources = matches.Select(x => new { x.SourceName, x.SourceReference, observedOnJalali = FormatJalaliDate(x.ObservedOn) }).ToArray() });
        });

        endpoints.MapPost("/api/umi-mom/market/forecasts", async (MarketForecastRequest r, UmiMomDbContext db,
            MarketDemandForecastService service, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.ProductCode) || string.IsNullOrWhiteSpace(r.MarketSegment) ||
                string.IsNullOrWhiteSpace(r.RegionCode) || string.IsNullOrWhiteSpace(r.UnitCode))
                return Results.BadRequest(new { error = "forecast_dimensions_required" });
            var history = await db.Set<MarketSalesObservation>().AsNoTracking().Where(x =>
                x.ProductCode == r.ProductCode && x.MarketSegment == r.MarketSegment &&
                x.RegionCode == r.RegionCode && x.UnitCode == r.UnitCode).OrderBy(x => x.PeriodNumber).ToListAsync(ct);
            MarketDemandForecastResult result;
            try { result = service.Forecast(history.Select(x => new MarketDemandForecastService.Observation(x.PeriodNumber, x.SoldQuantity, x.CapacityConstrained))); }
            catch (ArgumentException ex) { return Results.UnprocessableEntity(new { error = "insufficient_or_invalid_history", detail = ex.Message }); }
            var snapshot = JsonSerializer.Serialize(history.Select(x => new { x.PeriodNumber, x.SoldQuantity, x.CapacityConstrained, x.DataQualityScore, x.SourceName, x.SourceReference }));
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot)));
            var run = new MarketForecastRun { ProductCode = r.ProductCode, MarketSegment = r.MarketSegment,
                RegionCode = r.RegionCode, UnitCode = r.UnitCode, ForecastPeriodNumber = result.ForecastPeriodNumber,
                SelectedMethod = result.SelectedMethod, ForecastQuantity = result.ForecastQuantity,
                LowerQuantity = result.LowerQuantity, UpperQuantity = result.UpperQuantity, Mae = result.Mae,
                Rmse = result.Rmse, Wape = result.Wape, Bias = result.Bias,
                TrainingObservations = result.TrainingObservations, BacktestObservations = result.BacktestObservations,
                ModelVersion = result.ModelVersion, SnapshotHash = hash };
            db.Add(run); await db.SaveChangesAsync(ct);
            return Results.Created($"/api/umi-mom/market/forecasts/{run.Id}", new { run.Id, result.SelectedMethod,
                result.ForecastPeriodNumber, result.ForecastQuantity, result.LowerQuantity, result.UpperQuantity,
                result.Mae, result.Rmse, result.Wape, result.Bias, result.TrainingObservations,
                result.BacktestObservations, result.ModelVersion, run.IntervalType, run.SnapshotHash });
        });

        endpoints.MapGet("/api/umi-mom/market/forecasts", async (string? productCode, UmiMomDbContext db, CancellationToken ct) =>
        {
            var q = db.Set<MarketForecastRun>().AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(productCode)) q = q.Where(x => x.ProductCode == productCode);
            return Results.Ok(await q.OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct));
        });
        return endpoints;
    }

    private static bool TryParseJalaliDate(string? value, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim();
        const string persian = "\u06F0\u06F1\u06F2\u06F3\u06F4\u06F5\u06F6\u06F7\u06F8\u06F9";
        const string arabic = "\u0660\u0661\u0662\u0663\u0664\u0665\u0666\u0667\u0668\u0669";
        for (var i = 0; i < 10; i++)
            normalized = normalized.Replace(persian[i], (char)('0' + i)).Replace(arabic[i], (char)('0' + i));
        var parts = normalized.Split('/', '-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var year) ||
            !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var day)) return false;
        try
        {
            var calendar = new PersianCalendar();
            date = DateOnly.FromDateTime(calendar.ToDateTime(year, month, day, 0, 0, 0, 0));
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }

    private static string FormatJalaliDate(DateOnly date)
    {
        var calendar = new PersianCalendar();
        var value = date.ToDateTime(TimeOnly.MinValue);
        return $"{calendar.GetYear(value):0000}/{calendar.GetMonth(value):00}/{calendar.GetDayOfMonth(value):00}";
    }
}