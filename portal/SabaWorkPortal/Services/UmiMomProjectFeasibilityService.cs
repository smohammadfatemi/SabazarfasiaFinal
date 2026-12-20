namespace SabaWorkPortal.Services;

/// <summary>
/// Transparent deterministic project-feasibility calculations. Every scenario is an explicit
/// time-indexed net cash-flow series; no missing cash-flow item is silently treated as zero.
/// </summary>
public sealed class UmiMomProjectFeasibilityService
{
    public sealed record ScenarioInput(string Code, decimal Probability, IReadOnlyList<decimal> NetCashFlows);
    public sealed record ScenarioResult(string Code, decimal Probability, decimal Npv,
        decimal PeakCashDeficit, decimal WorkingCapitalNeed, decimal? Irr, decimal LossAmount);
    public sealed record Result(decimal ExpectedNpv, decimal ProbabilityOfLoss, decimal ExpectedLoss,
        decimal CvarLoss, decimal CvarConfidence, decimal WorstCaseNpv, decimal BestCaseNpv,
        IReadOnlyList<ScenarioResult> Scenarios);

    public Result Evaluate(IReadOnlyList<ScenarioInput> scenarios, decimal discountRatePerPeriod,
        decimal cvarConfidence = 0.95m, decimal openingAvailableCash = 0m)
    {
        ArgumentNullException.ThrowIfNull(scenarios);
        if (scenarios.Count == 0) throw new ArgumentException("At least one scenario is required.", nameof(scenarios));
        if (discountRatePerPeriod <= -1m || discountRatePerPeriod > 10m)
            throw new ArgumentOutOfRangeException(nameof(discountRatePerPeriod));
        if (cvarConfidence <= 0m || cvarConfidence >= 1m)
            throw new ArgumentOutOfRangeException(nameof(cvarConfidence));
        if (openingAvailableCash < 0m) throw new ArgumentOutOfRangeException(nameof(openingAvailableCash));

        var totalProbability = scenarios.Sum(x => x.Probability);
        if (scenarios.Any(x => string.IsNullOrWhiteSpace(x.Code) || x.Probability <= 0m ||
                               x.NetCashFlows is null || x.NetCashFlows.Count < 2 ||
                               x.NetCashFlows.Any(v => v is > 1_000_000_000_000_000m or < -1_000_000_000_000_000m)))
            throw new ArgumentException("Scenario code, positive probability and at least two finite cash-flow periods are required.", nameof(scenarios));
        if (Math.Abs(totalProbability - 1m) > 0.000001m)
            throw new ArgumentException("Scenario probabilities must sum to 1.", nameof(scenarios));
        var periodCount = scenarios[0].NetCashFlows.Count;
        if (scenarios.Any(x => x.NetCashFlows.Count != periodCount))
            throw new ArgumentException("All scenarios must use the same period calendar.", nameof(scenarios));
        if (scenarios.Select(x => x.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count() != scenarios.Count)
            throw new ArgumentException("Scenario codes must be unique.", nameof(scenarios));

        var results = scenarios.Select(s => CalculateScenario(s, discountRatePerPeriod, openingAvailableCash)).ToArray();
        var expectedNpv = results.Sum(x => x.Probability * x.Npv);
        var probabilityOfLoss = results.Where(x => x.Npv < 0m).Sum(x => x.Probability);
        var expectedLoss = results.Sum(x => x.Probability * x.LossAmount);
        var cvar = WeightedExpectedShortfall(results.Select(x => (x.LossAmount, x.Probability)), cvarConfidence);

        return new Result(expectedNpv, probabilityOfLoss, expectedLoss, cvar, cvarConfidence,
            results.Min(x => x.Npv), results.Max(x => x.Npv), results);
    }

    private static ScenarioResult CalculateScenario(ScenarioInput scenario, decimal rate, decimal openingCash)
    {
        decimal npv = 0m;
        decimal cumulative = openingCash;
        decimal peakDeficit = 0m;
        for (var period = 0; period < scenario.NetCashFlows.Count; period++)
        {
            var flow = scenario.NetCashFlows[period];
            var discountFactor = (decimal)Math.Pow((double)(1m + rate), period);
            if (discountFactor == 0m || double.IsInfinity((double)discountFactor))
                throw new ArgumentOutOfRangeException(nameof(rate), "Discount factor is outside the supported numeric range.");
            npv += flow / discountFactor;
            cumulative += flow;
            peakDeficit = Math.Max(peakDeficit, -cumulative);
        }

        return new ScenarioResult(scenario.Code, scenario.Probability, npv, peakDeficit,
            peakDeficit, CalculateIrr(scenario.NetCashFlows), Math.Max(0m, -npv));
    }

    /// <summary>Returns null when no unique conventional IRR is identifiable.</summary>
    private static decimal? CalculateIrr(IReadOnlyList<decimal> flows)
    {
        // Zero cash-flow periods do not constitute a sign change. Ignoring them for
        // conventionality detection avoids incorrectly suppressing IRR for [-100, 0, 150].
        var nonZeroFlows = flows.Where(x => x != 0m).ToArray();
        var signChanges = 0;
        for (var i = 1; i < nonZeroFlows.Length; i++)
            if ((nonZeroFlows[i - 1] < 0m && nonZeroFlows[i] > 0m) ||
                (nonZeroFlows[i - 1] > 0m && nonZeroFlows[i] < 0m))
                signChanges++;
        if (signChanges != 1 || !nonZeroFlows.Any(x => x < 0m) || !nonZeroFlows.Any(x => x > 0m)) return null;

        double Npv(double rate)
        {
            double total = 0d;
            for (var t = 0; t < flows.Count; t++) total += (double)flows[t] / Math.Pow(1d + rate, t);
            return total;
        }

        var low = -0.9999d;
        var high = 1d;
        var lowValue = Npv(low);
        var highValue = Npv(high);
        while (Math.Sign(lowValue) == Math.Sign(highValue) && high < 1_000_000d)
        {
            high = high * 2d + 1d;
            highValue = Npv(high);
        }
        if (Math.Sign(lowValue) == Math.Sign(highValue)) return null;

        for (var i = 0; i < 200; i++)
        {
            var mid = (low + high) / 2d;
            var value = Npv(mid);
            if (Math.Abs(value) < 0.000001d) return (decimal)mid;
            if (Math.Sign(value) == Math.Sign(lowValue)) { low = mid; lowValue = value; }
            else high = mid;
        }
        return (decimal)((low + high) / 2d);
    }

    /// <summary>Weighted empirical expected shortfall, including a fractional boundary observation.</summary>
    private static decimal WeightedExpectedShortfall(IEnumerable<(decimal Loss, decimal Probability)> observations,
        decimal confidence)
    {
        var tailMass = 1m - confidence;
        var remaining = tailMass;
        decimal weightedLoss = 0m;
        foreach (var item in observations.OrderByDescending(x => x.Loss))
        {
            var take = Math.Min(remaining, item.Probability);
            if (take > 0m) weightedLoss += take * item.Loss;
            remaining -= take;
            if (remaining <= 0m) break;
        }
        if (remaining > 0.000001m) throw new InvalidOperationException("Scenario probability mass is insufficient for CVaR.");
        return weightedLoss / tailMass;
    }
}
