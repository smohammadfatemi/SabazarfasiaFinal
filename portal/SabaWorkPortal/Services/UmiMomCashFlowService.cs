namespace SabaWorkPortal.Services;

public sealed class UmiMomCashFlowService
{
    public sealed record PeriodInput(int PeriodNumber, decimal CertainInflows, decimal ExpectedProbabilisticInflows, decimal Outflows, decimal DiscountRate);
    public sealed record PeriodResult(int PeriodNumber, decimal OpeningCash, decimal NetCashFlow, decimal ClosingCash, decimal DiscountedNetCashFlow);
    public sealed record Result(decimal NetPresentValue, decimal PeakCashDeficit, decimal WorkingCapitalNeed, IReadOnlyList<PeriodResult> Periods);

    public Result Evaluate(IEnumerable<PeriodInput> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var periods = source.OrderBy(x => x.PeriodNumber).ToArray();
        if (periods.Length == 0) throw new ArgumentException("At least one cash-flow period is required.", nameof(source));
        if (periods.Any(x => x.PeriodNumber < 1)) throw new ArgumentOutOfRangeException(nameof(source), "Period numbers start at one.");
        if (periods.Select(x => x.PeriodNumber).Distinct().Count() != periods.Length)
            throw new ArgumentException("Cash-flow period numbers must be unique within a scenario.", nameof(source));
        if (periods.Any(x => x.CertainInflows < 0 || x.ExpectedProbabilisticInflows < 0 || x.Outflows < 0))
            throw new ArgumentOutOfRangeException(nameof(source), "Cash inflows and outflows cannot be negative.");
        if (periods.Any(x => x.DiscountRate <= -1m))
            throw new ArgumentOutOfRangeException(nameof(source), "Per-period discount rate must be greater than -100%.");

        var results = new List<PeriodResult>(periods.Length);
        decimal opening = 0m;
        decimal npv = 0m;
        decimal discountFactor = 1m;
        var previousPeriod = 0;
        foreach (var period in periods)
        {
            if (period.PeriodNumber != previousPeriod + 1)
                throw new ArgumentException("Cash-flow periods must be consecutive and start at one.", nameof(source));
            var net = period.CertainInflows + period.ExpectedProbabilisticInflows - period.Outflows;
            var closing = opening + net;
            discountFactor *= 1m + period.DiscountRate;
            var discounted = net / discountFactor;
            npv += discounted;
            results.Add(new PeriodResult(period.PeriodNumber, opening, net, closing, discounted));
            opening = closing;
            previousPeriod = period.PeriodNumber;
        }

        var deficit = Math.Max(0m, -results.Min(x => x.ClosingCash));
        return new Result(decimal.Round(npv, 4, MidpointRounding.AwayFromZero),
            decimal.Round(deficit, 4, MidpointRounding.AwayFromZero),
            decimal.Round(deficit, 4, MidpointRounding.AwayFromZero), results);
    }
}
