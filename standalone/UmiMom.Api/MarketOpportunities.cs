using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class MarketOpportunity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int Version { get; set; } = 1;
    public string ProductCode { get; set; } = "";
    public string MarketSegment { get; set; } = "";
    public string RegionCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string CurrencyCode { get; set; } = "";
    public decimal? ExpectedQuantity { get; set; }
    public decimal? ExpectedNetUnitPrice { get; set; }
    public decimal? VariableUnitCost { get; set; }
    public decimal? IncrementalCostIfWon { get; set; }
    public decimal? AcquisitionCost { get; set; }
    public decimal? WinProbability { get; set; }
    public int? WinProbabilityHorizonDays { get; set; }
    public string ProbabilityCalibrationStatus { get; set; } = "UNAVAILABLE";
    public string? ProbabilityModelVersion { get; set; }
    public string CapacityStatus { get; set; } = "UNKNOWN";
    public decimal? RiskScore { get; set; }
    public decimal? UrgencyScore { get; set; }
    public decimal? DataQualityScore { get; set; }
    public bool? HardBlocker { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MarketOpportunityScoreSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OpportunityId { get; set; }
    public int OpportunityVersion { get; set; }
    public DateTime ScoredAtUtc { get; set; } = DateTime.UtcNow;
    public string ScoringVersion { get; set; } = "UMI-MOM-MARKET-OPPORTUNITY-0.1";
    public decimal? WinProbability { get; set; }
    public int? WinProbabilityHorizonDays { get; set; }
    public decimal? ExpectedContribution { get; set; }
    public decimal? ExpectedValue { get; set; }
    public decimal? ActionPriorityScore { get; set; }
    public string CapacityStatus { get; set; } = "UNKNOWN";
    public decimal? RiskScore { get; set; }
    public decimal? UrgencyScore { get; set; }
    public decimal? DataQualityScore { get; set; }
    public string RecommendedAction { get; set; } = "REVIEW";
    public string ReasonsJson { get; set; } = "[]";
    public string FeatureSnapshotJson { get; set; } = "{}";
    public string SnapshotHash { get; set; } = "";
    public string? ProbabilityModelVersion { get; set; }
    public MarketOpportunity? Opportunity { get; set; }
}

public sealed class MarketOpportunityConfiguration : IEntityTypeConfiguration<MarketOpportunity>
{
    public void Configure(EntityTypeBuilder<MarketOpportunity> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.Code, x.Version }).IsUnique();
        b.Property(x => x.Code).HasMaxLength(40).IsRequired();
        b.Property(x => x.Title).HasMaxLength(180).IsRequired();
        b.Property(x => x.ProductCode).HasMaxLength(80).IsRequired();
        b.Property(x => x.MarketSegment).HasMaxLength(120).IsRequired();
        b.Property(x => x.RegionCode).HasMaxLength(40).IsRequired();
        b.Property(x => x.UnitCode).HasMaxLength(40).IsRequired();
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.ProbabilityCalibrationStatus).HasMaxLength(20).IsRequired();
        b.Property(x => x.ProbabilityModelVersion).HasMaxLength(100);
        b.Property(x => x.CapacityStatus).HasMaxLength(20).IsRequired();
        foreach (var n in new[] { nameof(MarketOpportunity.ExpectedQuantity), nameof(MarketOpportunity.ExpectedNetUnitPrice),
            nameof(MarketOpportunity.VariableUnitCost), nameof(MarketOpportunity.IncrementalCostIfWon),
            nameof(MarketOpportunity.AcquisitionCost), nameof(MarketOpportunity.WinProbability),
            nameof(MarketOpportunity.RiskScore), nameof(MarketOpportunity.UrgencyScore), nameof(MarketOpportunity.DataQualityScore) })
            b.Property<decimal?>(n).HasPrecision(20, 6);
    }
}

public sealed class MarketOpportunityScoreConfiguration : IEntityTypeConfiguration<MarketOpportunityScoreSnapshot>
{
    public void Configure(EntityTypeBuilder<MarketOpportunityScoreSnapshot> b)
    {
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Opportunity).WithMany().HasForeignKey(x => x.OpportunityId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.OpportunityId, x.ScoredAtUtc });
        foreach (var n in new[] { nameof(MarketOpportunityScoreSnapshot.WinProbability), nameof(MarketOpportunityScoreSnapshot.ExpectedContribution),
            nameof(MarketOpportunityScoreSnapshot.ExpectedValue), nameof(MarketOpportunityScoreSnapshot.ActionPriorityScore),
            nameof(MarketOpportunityScoreSnapshot.RiskScore), nameof(MarketOpportunityScoreSnapshot.UrgencyScore),
            nameof(MarketOpportunityScoreSnapshot.DataQualityScore) })
            b.Property<decimal?>(n).HasPrecision(20, 6);
        b.Property(x => x.ScoringVersion).HasMaxLength(100).IsRequired();
        b.Property(x => x.CapacityStatus).HasMaxLength(20).IsRequired();
        b.Property(x => x.RecommendedAction).HasMaxLength(30).IsRequired();
        b.Property(x => x.ReasonsJson).HasColumnType("TEXT").IsRequired();
        b.Property(x => x.FeatureSnapshotJson).HasColumnType("TEXT").IsRequired();
        b.Property(x => x.SnapshotHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.ProbabilityModelVersion).HasMaxLength(100);
    }
}

public sealed record MarketOpportunityCreateRequest(string? Code, string? Title, string? ProductCode,
    string? MarketSegment, string? RegionCode, string? UnitCode, string? CurrencyCode,
    decimal? ExpectedQuantity, decimal? ExpectedNetUnitPrice, decimal? VariableUnitCost,
    decimal? IncrementalCostIfWon, decimal? AcquisitionCost, decimal? WinProbability,
    int? WinProbabilityHorizonDays, string? ProbabilityCalibrationStatus, string? ProbabilityModelVersion,
    string? CapacityStatus, decimal? RiskScore, decimal? UrgencyScore, decimal? DataQualityScore, bool? HardBlocker);

public sealed record MarketOpportunityScoreResult(Guid SnapshotId, Guid OpportunityId, int OpportunityVersion,
    decimal? WinProbability, int? WinProbabilityHorizonDays, decimal? ExpectedContribution,
    decimal? ExpectedValue, decimal? ActionPriorityScore, string CapacityStatus, decimal? RiskScore,
    decimal? UrgencyScore, decimal? DataQualityScore, string RecommendedAction,
    IReadOnlyList<string> Reasons, string ScoringVersion, string? ProbabilityModelVersion,
    string SnapshotHash);

public sealed class MarketOpportunityScoringService
{
    public MarketOpportunityScoreResult Score(MarketOpportunity x)
    {
        ArgumentNullException.ThrowIfNull(x);
        var reasons = new List<string>();
        decimal? expectedContribution = null;
        if (x.ExpectedQuantity is > 0m && x.ExpectedNetUnitPrice is >= 0m &&
            x.VariableUnitCost is >= 0m && x.IncrementalCostIfWon is >= 0m)
            expectedContribution = x.ExpectedQuantity.Value * (x.ExpectedNetUnitPrice.Value - x.VariableUnitCost.Value) - x.IncrementalCostIfWon.Value;
        else
            reasons.Add("مقدار، قیمت خالص، هزینه متغیر یا هزینه افزایشی برای محاسبه مشارکت کامل نیست.");

        var calibrated = x.ProbabilityCalibrationStatus == "VALIDATED" &&
            x.WinProbability is >= 0m and <= 1m && x.WinProbabilityHorizonDays is > 0 &&
            !string.IsNullOrWhiteSpace(x.ProbabilityModelVersion);
        decimal? expectedValue = calibrated && expectedContribution.HasValue && x.AcquisitionCost is >= 0m
            ? x.WinProbability!.Value * expectedContribution.Value - x.AcquisitionCost.Value
            : null;
        if (!calibrated) reasons.Add("احتمال برد کالیبره‌شده و نسخه مدل معتبر در دسترس نیست؛ EV محاسبه نمی‌شود.");
        if (x.AcquisitionCost is null or < 0m) reasons.Add("هزینه جذب افزایشی معتبر ثبت نشده است.");
        if (x.CapacityStatus == "UNKNOWN") reasons.Add("تناسب ظرفیت هنوز بررسی نشده است.");
        if (x.RiskScore is null) reasons.Add("شاخص ریسک ثبت نشده است.");
        if (x.UrgencyScore is null) reasons.Add("شاخص فوریت تجاری ثبت نشده است.");
        if (x.DataQualityScore is null) reasons.Add("کیفیت داده امتیازدهی نشده است.");
        if (x.HardBlocker is null) reasons.Add("گیت مانع سخت هنوز بررسی نشده است.");

        string action;
        if (x.HardBlocker == true)
        {
            action = "STOP";
            reasons.Add("مانع سخت قانونی، اعتباری یا فنی ثبت شده است.");
        }
        else if (x.HardBlocker is null || expectedValue is null || x.CapacityStatus == "UNKNOWN" ||
                 x.RiskScore is null || x.UrgencyScore is null || x.DataQualityScore is null)
        {
            action = "REVIEW";
        }
        else if (x.CapacityStatus == "INCOMPATIBLE" || expectedContribution <= 0m || expectedValue <= 0m)
        {
            action = "NEGOTIATE";
            if (x.CapacityStatus == "INCOMPATIBLE") reasons.Add("تناسب ظرفیت فعلی تأیید نشده است؛ مذاکره مقدار یا موعد لازم است.");
            if (expectedContribution <= 0m) reasons.Add("حاشیه مشارکت مورد انتظار در صورت برد مثبت نیست.");
            if (expectedValue <= 0m) reasons.Add("ارزش مورد انتظار پس از هزینه جذب مثبت نیست.");
        }
        else if (x.CapacityStatus == "COMPATIBLE")
        {
            action = "REVIEW";
            reasons.Add("APS weights and risk threshold are not approved; automatic ranking is disabled.");
        }
        else
        {
            action = "REVIEW";
            reasons.Add("وضعیت ظرفیت خارج از مقادیر شناخته‌شده است.");
        }

        // DOC08 does not approve final APS weights; do not fabricate a composite score.
        return new(Guid.NewGuid(), x.Id, x.Version, calibrated ? x.WinProbability : null,
            calibrated ? x.WinProbabilityHorizonDays : null, expectedContribution, expectedValue, null,
            x.CapacityStatus, x.RiskScore, x.UrgencyScore, x.DataQualityScore, action, reasons,
            "UMI-MOM-MARKET-OPPORTUNITY-0.1", calibrated ? x.ProbabilityModelVersion : null, "");
    }
}

public static class MarketOpportunityEndpoints
{
    public static IEndpointRouteBuilder MapMarketOpportunityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/umi-mom/market/opportunities", async (MarketOpportunityCreateRequest r,
            UmiMomDbContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Code) || r.Code.Trim().Length > 40 ||
                string.IsNullOrWhiteSpace(r.Title) || r.Title.Trim().Length > 180 ||
                string.IsNullOrWhiteSpace(r.ProductCode) || string.IsNullOrWhiteSpace(r.MarketSegment) ||
                string.IsNullOrWhiteSpace(r.RegionCode) || string.IsNullOrWhiteSpace(r.UnitCode) ||
                string.IsNullOrWhiteSpace(r.CurrencyCode) || r.CurrencyCode.Trim().Length != 3)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["opportunity"] = ["شناسه، عنوان، محصول، بازار، منطقه، واحد و ارز الزامی هستند."] });
            var calibration = (r.ProbabilityCalibrationStatus ?? "UNAVAILABLE").Trim().ToUpperInvariant();
            if (calibration is not ("UNAVAILABLE" or "VALIDATED"))
                return Results.BadRequest(new { error = "invalid_probability_calibration_status" });
            if (r.WinProbability is not null && (r.WinProbability < 0m || r.WinProbability > 1m))
                return Results.BadRequest(new { error = "win_probability_out_of_range" });
            if (calibration == "VALIDATED" && (r.WinProbability is null || r.WinProbabilityHorizonDays is null or <= 0 || string.IsNullOrWhiteSpace(r.ProbabilityModelVersion)))
                return Results.BadRequest(new { error = "validated_probability_requires_horizon_and_model_version" });
            if (calibration == "UNAVAILABLE" && r.WinProbability is not null)
                return Results.BadRequest(new { error = "uncalibrated_probability_cannot_be_used" });
            if (new[] { r.ExpectedQuantity, r.ExpectedNetUnitPrice, r.VariableUnitCost, r.IncrementalCostIfWon, r.AcquisitionCost }.Any(v => v < 0m) ||
                r.ExpectedQuantity == 0m || r.RiskScore is < 0m or > 1m || r.UrgencyScore is < 0m or > 1m || r.DataQualityScore is < 0m or > 1m)
                return Results.BadRequest(new { error = "opportunity_numeric_input_out_of_range" });
            var capacity = (r.CapacityStatus ?? "UNKNOWN").Trim().ToUpperInvariant();
            if (capacity is not ("COMPATIBLE" or "INCOMPATIBLE" or "UNKNOWN"))
                return Results.BadRequest(new { error = "invalid_capacity_status" });
            var code = r.Code.Trim().ToUpperInvariant();
            var version = (await db.Set<MarketOpportunity>().Where(x => x.Code == code).Select(x => (int?)x.Version).MaxAsync(ct) ?? 0) + 1;
            var item = new MarketOpportunity
            {
                Code = code, Title = r.Title.Trim(), Version = version, ProductCode = r.ProductCode.Trim(),
                MarketSegment = r.MarketSegment.Trim(), RegionCode = r.RegionCode.Trim(), UnitCode = r.UnitCode.Trim(),
                CurrencyCode = r.CurrencyCode.Trim().ToUpperInvariant(), ExpectedQuantity = r.ExpectedQuantity,
                ExpectedNetUnitPrice = r.ExpectedNetUnitPrice, VariableUnitCost = r.VariableUnitCost,
                IncrementalCostIfWon = r.IncrementalCostIfWon, AcquisitionCost = r.AcquisitionCost,
                WinProbability = r.WinProbability, WinProbabilityHorizonDays = r.WinProbabilityHorizonDays,
                ProbabilityCalibrationStatus = calibration, ProbabilityModelVersion = r.ProbabilityModelVersion,
                CapacityStatus = capacity, RiskScore = r.RiskScore, UrgencyScore = r.UrgencyScore,
                DataQualityScore = r.DataQualityScore, HardBlocker = r.HardBlocker
            };
            db.Add(item); await db.SaveChangesAsync(ct);
            return Results.Created($"/api/umi-mom/market/opportunities/{item.Id}", new { item.Id, item.Code, item.Version });
        });

        endpoints.MapGet("/api/umi-mom/market/opportunities", async (UmiMomDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Set<MarketOpportunity>().AsNoTracking().OrderByDescending(x => x.CreatedAtUtc)
                .Take(100).ToListAsync(ct)));

        endpoints.MapPost("/api/umi-mom/market/opportunities/{id:guid}/score", async (Guid id,
            UmiMomDbContext db, MarketOpportunityScoringService service, CancellationToken ct) =>
        {
            var item = await db.Set<MarketOpportunity>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            var preliminary = service.Score(item);
            var featureSnapshot = JsonSerializer.Serialize(new { item.Code, item.Version, item.ProductCode, item.MarketSegment,
                item.RegionCode, item.UnitCode, item.CurrencyCode, item.ExpectedQuantity, item.ExpectedNetUnitPrice,
                item.VariableUnitCost, item.IncrementalCostIfWon, item.AcquisitionCost, item.WinProbability,
                item.WinProbabilityHorizonDays, item.ProbabilityCalibrationStatus, item.ProbabilityModelVersion,
                item.CapacityStatus, item.RiskScore, item.UrgencyScore, item.DataQualityScore, item.HardBlocker });
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(featureSnapshot)));
            var snapshot = new MarketOpportunityScoreSnapshot
            {
                Id = preliminary.SnapshotId, OpportunityId = item.Id, OpportunityVersion = item.Version,
                WinProbability = preliminary.WinProbability, WinProbabilityHorizonDays = preliminary.WinProbabilityHorizonDays,
                ExpectedContribution = preliminary.ExpectedContribution, ExpectedValue = preliminary.ExpectedValue,
                ActionPriorityScore = null, CapacityStatus = preliminary.CapacityStatus, RiskScore = preliminary.RiskScore,
                UrgencyScore = preliminary.UrgencyScore, DataQualityScore = preliminary.DataQualityScore,
                RecommendedAction = preliminary.RecommendedAction, ReasonsJson = JsonSerializer.Serialize(preliminary.Reasons),
                FeatureSnapshotJson = featureSnapshot, SnapshotHash = hash, ProbabilityModelVersion = preliminary.ProbabilityModelVersion
            };
            db.Add(snapshot); await db.SaveChangesAsync(ct);
            return Results.Created($"/api/umi-mom/market/opportunities/{id}/scores/{snapshot.Id}",
                preliminary with { SnapshotHash = hash });
        });

        endpoints.MapGet("/api/umi-mom/market/opportunities/{id:guid}/scores", async (Guid id,
            UmiMomDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Set<MarketOpportunityScoreSnapshot>().AsNoTracking()
                .Where(x => x.OpportunityId == id).OrderByDescending(x => x.ScoredAtUtc).ToListAsync(ct)));
        return endpoints;
    }
}
