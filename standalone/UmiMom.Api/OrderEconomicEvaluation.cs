using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public sealed class OrderEconomicCase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string CurrencyCode { get; set; } = "";
    public int Version { get; set; } = 1;
    public decimal Quantity { get; set; }
    public decimal NetUnitPrice { get; set; }
    public decimal VariableUnitCost { get; set; }
    public decimal IncrementalFixedCost { get; set; }
    public decimal OpportunityCost { get; set; }
    public decimal FinancingCost { get; set; }
    public decimal ExpectedRiskLoss { get; set; }
    public decimal TargetProfit { get; set; }
    public decimal WorkingCapitalNeed { get; set; }
    public decimal AvailableLiquidity { get; set; }
    public decimal BottleneckHoursRequired { get; set; }
    public decimal BottleneckHoursAvailable { get; set; }
    public bool? CapacityFeasible { get; set; }
    public bool? DeliveryFeasible { get; set; }
    public bool? HardBlocker { get; set; }
    public string AssumptionsJson { get; set; } = "{}";
    public string ModelVersion { get; set; } = "UMI-MOM-OrderEconomic-0.1";
    public string? SourceSnapshotHash { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class OrderEconomicCaseConfiguration : IEntityTypeConfiguration<OrderEconomicCase>
{
    public void Configure(EntityTypeBuilder<OrderEconomicCase> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.Code, x.Version }).IsUnique();
        b.Property(x => x.Code).HasMaxLength(40).IsRequired();
        b.Property(x => x.Title).HasMaxLength(180).IsRequired();
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        b.Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
        b.Property(x => x.AssumptionsJson).HasMaxLength(8000).IsRequired();
        b.Property(x => x.SourceSnapshotHash).HasMaxLength(64);
        foreach (var name in new[] { nameof(OrderEconomicCase.Quantity), nameof(OrderEconomicCase.NetUnitPrice),
            nameof(OrderEconomicCase.VariableUnitCost), nameof(OrderEconomicCase.IncrementalFixedCost),
            nameof(OrderEconomicCase.OpportunityCost), nameof(OrderEconomicCase.FinancingCost),
            nameof(OrderEconomicCase.ExpectedRiskLoss), nameof(OrderEconomicCase.TargetProfit),
            nameof(OrderEconomicCase.WorkingCapitalNeed), nameof(OrderEconomicCase.AvailableLiquidity),
            nameof(OrderEconomicCase.BottleneckHoursRequired), nameof(OrderEconomicCase.BottleneckHoursAvailable) })
            b.Property<decimal>(name).HasPrecision(20, 4);
        b.ToTable(t => t.HasCheckConstraint("CK_OrderEconomicCases_NonNegative",
            "[Quantity] > 0 AND [NetUnitPrice] >= 0 AND [VariableUnitCost] >= 0 AND [IncrementalFixedCost] >= 0 AND [OpportunityCost] >= 0 AND [FinancingCost] >= 0 AND [ExpectedRiskLoss] >= 0 AND [TargetProfit] >= 0 AND [WorkingCapitalNeed] >= 0 AND [AvailableLiquidity] >= 0 AND [BottleneckHoursRequired] > 0 AND [BottleneckHoursAvailable] >= 0"));
    }
}

public sealed record OrderEconomicCreateRequest(string? Code, string? Title, string? CurrencyCode,
    decimal? Quantity, decimal? NetUnitPrice, decimal? VariableUnitCost, decimal? IncrementalFixedCost,
    decimal? OpportunityCost, decimal? FinancingCost, decimal? ExpectedRiskLoss, decimal? TargetProfit,
    decimal? WorkingCapitalNeed, decimal? AvailableLiquidity, decimal? BottleneckHoursRequired,
    decimal? BottleneckHoursAvailable, bool? CapacityFeasible, bool? DeliveryFeasible, bool? HardBlocker,
    string? AssumptionsJson, string? SourceSnapshotHash);

public sealed record OrderEconomicResult(Guid Id, string Code, int Version, string CurrencyCode,
    decimal ContributionMarginPerUnit, decimal TotalContribution, decimal RelevantCostTotal,
    decimal ExpectedOrderProfit, decimal? BreakEvenQuantity, decimal? MarginOfSafetyQuantity,
    decimal? MarginOfSafetyPercent, decimal MinimumEconomicUnitPrice, decimal ContributionPerBottleneckHour,
    decimal WorkingCapitalNeed, decimal AvailableLiquidity, bool LiquidityFeasible,
    string RecommendedDecision, IReadOnlyList<string> DecisionReasons, string ApprovalStatus,
    bool RequiresHumanApproval, string ModelVersion);

public sealed class OrderEconomicEvaluationService
{
    public OrderEconomicResult Evaluate(OrderEconomicCase x)
    {
        ArgumentNullException.ThrowIfNull(x);
        if (x.Quantity <= 0 || x.NetUnitPrice < 0 || x.VariableUnitCost < 0 ||
            x.IncrementalFixedCost < 0 || x.OpportunityCost < 0 || x.FinancingCost < 0 ||
            x.ExpectedRiskLoss < 0 || x.TargetProfit < 0 || x.WorkingCapitalNeed < 0 ||
            x.AvailableLiquidity < 0 || x.BottleneckHoursRequired <= 0 || x.BottleneckHoursAvailable < 0)
            throw new ArgumentOutOfRangeException(nameof(x), "Order economic inputs are outside the permitted range.");

        var cm = x.NetUnitPrice - x.VariableUnitCost;
        var contribution = cm * x.Quantity;
        var relevantCosts = x.IncrementalFixedCost + x.OpportunityCost + x.FinancingCost + x.ExpectedRiskLoss;
        var profit = contribution - relevantCosts;
        decimal? breakEven = cm > 0 ? relevantCosts / cm : null;
        decimal? marginOfSafety = breakEven.HasValue ? x.Quantity - breakEven.Value : null;
        decimal? marginPercent = marginOfSafety.HasValue ? marginOfSafety.Value / x.Quantity : null;
        var minimumPrice = x.VariableUnitCost + (relevantCosts + x.TargetProfit) / x.Quantity;
        var contributionPerBottleneckHour = contribution / x.BottleneckHoursRequired;
        var liquidityFeasible = x.AvailableLiquidity >= x.WorkingCapitalNeed;
        var reasons = new List<string>();
        string decision;

        if (x.HardBlocker is null || x.CapacityFeasible is null || x.DeliveryFeasible is null)
        {
            decision = "REVIEW";
            reasons.Add("اطلاعات مانع سخت، امکان ظرفیت یا امکان تحویل هنوز تأیید نشده است.");
        }
        else if (x.HardBlocker.Value)
        {
            decision = "REJECT";
            reasons.Add("مانع سخت فنی، قانونی یا اعتباری ثبت شده است.");
        }
        else if (cm <= 0m)
        {
            decision = "REJECT";
            reasons.Add("حاشیه مشارکت واحد صفر یا منفی است.");
        }
        else if (!x.CapacityFeasible.Value || !x.DeliveryFeasible.Value || !liquidityFeasible || profit < x.TargetProfit)
        {
            decision = "NEGOTIATE";
            if (!x.CapacityFeasible.Value) reasons.Add("ظرفیت فعلی برای سفارش کافی نیست.");
            if (!x.DeliveryFeasible.Value) reasons.Add("موعد تحویل فعلی شدنی نیست.");
            if (!liquidityFeasible) reasons.Add("نیاز سرمایه در گردش از نقدینگی در دسترس بیشتر است.");
            if (profit < x.TargetProfit) reasons.Add("سود برآوردی به هدف سود مصوب نمی‌رسد.");
        }
        else
        {
            decision = "ACCEPT";
            reasons.Add("حاشیه مشارکت، سود هدف، نقدینگی، ظرفیت و موعد از گیت‌های ثبت‌شده عبور کرده‌اند.");
        }

        return new OrderEconomicResult(x.Id, x.Code, x.Version, x.CurrencyCode, cm, contribution,
            relevantCosts, profit, breakEven, marginOfSafety, marginPercent,
            minimumPrice, contributionPerBottleneckHour, x.WorkingCapitalNeed, x.AvailableLiquidity,
            liquidityFeasible, decision, reasons, "PENDING_HUMAN_APPROVAL", true, x.ModelVersion);
    }
}

public static class OrderEconomicEndpoints
{
    public static IEndpointRouteBuilder MapOrderEconomicEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/umi-mom/orders", async (UmiMomDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Set<OrderEconomicCase>().AsNoTracking().OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new { x.Id, x.Code, x.Title, x.Version, x.CurrencyCode, x.CreatedAtUtc }).ToListAsync(ct)));

        endpoints.MapPost("/api/umi-mom/orders", async (OrderEconomicCreateRequest r, UmiMomDbContext db,
            OrderEconomicEvaluationService evaluator, CancellationToken ct) =>
        {
            var required = new decimal?[] { r.Quantity, r.NetUnitPrice, r.VariableUnitCost, r.IncrementalFixedCost,
                r.OpportunityCost, r.FinancingCost, r.ExpectedRiskLoss, r.TargetProfit, r.WorkingCapitalNeed,
                r.AvailableLiquidity, r.BottleneckHoursRequired, r.BottleneckHoursAvailable };
            if (string.IsNullOrWhiteSpace(r.Code) || r.Code.Trim().Length > 40 ||
                string.IsNullOrWhiteSpace(r.Title) || r.Title.Trim().Length > 180 ||
                string.IsNullOrWhiteSpace(r.CurrencyCode) || r.CurrencyCode.Trim().Length != 3 ||
                required.Any(v => v is null) || r.CapacityFeasible is null || r.DeliveryFeasible is null || r.HardBlocker is null ||
                required.Any(v => v < 0m) || r.Quantity <= 0m || r.BottleneckHoursRequired <= 0m)
                return Results.ValidationProblem(new Dictionary<string, string[]> {
                    ["order"] = ["تمام محرک‌های اقتصادی، نقدینگی، گلوگاه و وضعیت گیت‌ها باید صریحاً ثبت شوند؛ مقدار نامشخص صفر فرض نمی‌شود."]
                });

            var code = r.Code.Trim().ToUpperInvariant();
            var version = (await db.Set<OrderEconomicCase>().Where(x => x.Code == code)
                .Select(x => (int?)x.Version).MaxAsync(ct) ?? 0) + 1;
            var item = new OrderEconomicCase {
                Code = code, Title = r.Title.Trim(), CurrencyCode = r.CurrencyCode.Trim().ToUpperInvariant(),
                Version = version, Quantity = r.Quantity!.Value, NetUnitPrice = r.NetUnitPrice!.Value,
                VariableUnitCost = r.VariableUnitCost!.Value, IncrementalFixedCost = r.IncrementalFixedCost!.Value,
                OpportunityCost = r.OpportunityCost!.Value, FinancingCost = r.FinancingCost!.Value,
                ExpectedRiskLoss = r.ExpectedRiskLoss!.Value, TargetProfit = r.TargetProfit!.Value,
                WorkingCapitalNeed = r.WorkingCapitalNeed!.Value, AvailableLiquidity = r.AvailableLiquidity!.Value,
                BottleneckHoursRequired = r.BottleneckHoursRequired!.Value, BottleneckHoursAvailable = r.BottleneckHoursAvailable!.Value,
                CapacityFeasible = r.CapacityFeasible, DeliveryFeasible = r.DeliveryFeasible, HardBlocker = r.HardBlocker,
                AssumptionsJson = r.AssumptionsJson ?? "{}", SourceSnapshotHash = r.SourceSnapshotHash
            };
            var result = evaluator.Evaluate(item);
            db.Set<OrderEconomicCase>().Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/umi-mom/orders/{item.Id}/evaluation", result);
        });

        endpoints.MapGet("/api/umi-mom/orders/{id:guid}/evaluation", async (Guid id, UmiMomDbContext db,
            OrderEconomicEvaluationService evaluator, CancellationToken ct) =>
        {
            var item = await db.Set<OrderEconomicCase>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            return item is null ? Results.NotFound() : Results.Ok(evaluator.Evaluate(item));
        });
        return endpoints;
    }
}
