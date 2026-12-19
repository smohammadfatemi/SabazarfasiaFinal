namespace SabaWorkPortal.Services;

public sealed class UmiMomDemandForecastService
{
    public enum BaselineMethod { Naive, MovingAverage3, SeasonalNaive12 }
    public sealed record Observation(int PeriodNumber, decimal Quantity, bool CapacityConstrained);
    public sealed record ForecastResult(BaselineMethod SelectedMethod, decimal ForecastQuantity,
        decimal LowerQuantity, decimal UpperQuantity, decimal Mae, decimal Rmse, decimal Wape,
        decimal Bias, int TrainingObservations, int BacktestObservations, string ModelVersion);

    public ForecastResult Forecast(IEnumerable<Observation> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var all = source.OrderBy(x => x.PeriodNumber).ToArray();
        if (all.Length < 4) throw new ArgumentException("At least four historical periods are required.", nameof(source));
        if (all.Any(x => x.PeriodNumber < 1 || x.Quantity < 0))
            throw new ArgumentOutOfRangeException(nameof(source), "Period number and demand must be valid.");
        if (all.Select(x => x.PeriodNumber).Distinct().Count() != all.Length)
            throw new ArgumentException("Historical period numbers must be unique.", nameof(source));
        if (all.Zip(all.Skip(1), (a,b) => b.PeriodNumber == a.PeriodNumber + 1).Any(x => !x))
            throw new ArgumentException("Historical periods must be consecutive and gap-free.", nameof(source));

        var usableCount = all.Count(x => !x.CapacityConstrained);
        if (usableCount < 4)
            throw new ArgumentException("At least four unconstrained demand observations are required.", nameof(source));

        var candidates = new List<(BaselineMethod Method, List<decimal> Actual, List<decimal> Predicted)>();
        foreach (var method in new[] { BaselineMethod.Naive, BaselineMethod.MovingAverage3, BaselineMethod.SeasonalNaive12 })
        {
            var actual = new List<decimal>();
            var predicted = new List<decimal>();
            for (var i = 1; i < all.Length; i++)
            {
                if (all[i].CapacityConstrained) continue;
                var forecast = Predict(all.Take(i).ToArray(), all[i].PeriodNumber, method);
                if (forecast is null) continue;
                actual.Add(all[i].Quantity);
                predicted.Add(forecast.Value);
            }
            if (actual.Count > 0) candidates.Add((method, actual, predicted));
        }
        if (candidates.Count == 0) throw new ArgumentException("There is insufficient history for rolling-origin backtesting.", nameof(source));

        var selected = candidates.OrderBy(x => Metrics(x.Actual, x.Predicted).Wape)
            .ThenBy(x => Metrics(x.Actual, x.Predicted).Mae).First();
        var finalForecast = Predict(all, all[^1].PeriodNumber + 1, selected.Method)
            ?? throw new InvalidOperationException("The selected baseline could not produce the next-period forecast.");
        var metrics = Metrics(selected.Actual, selected.Predicted);
        var lower = Math.Max(0m, finalForecast - metrics.Mae);
        var upper = finalForecast + metrics.Mae;
        return new(selected.Method, decimal.Round(finalForecast, 4), decimal.Round(lower, 4),
            decimal.Round(upper, 4), decimal.Round(metrics.Mae, 4), decimal.Round(metrics.Rmse, 4),
            decimal.Round(metrics.Wape, 6), decimal.Round(metrics.Bias, 6), usableCount,
            selected.Actual.Count, $"UMI-MOM-BASELINE-{selected.Method}-0.2");
    }

    private static decimal? Predict(IReadOnlyList<Observation> history, int targetPeriod, BaselineMethod method)
    {
        var usable = history.Where(x => !x.CapacityConstrained).OrderBy(x => x.PeriodNumber).ToArray();
        var lastThreeCalendarPeriods = history.Where(x => x.PeriodNumber >= targetPeriod - 3 && x.PeriodNumber < targetPeriod && !x.CapacityConstrained).ToArray();
        return method switch
        {
            BaselineMethod.Naive when usable.Length >= 1 => usable[^1].Quantity,
            BaselineMethod.MovingAverage3 when lastThreeCalendarPeriods.Length == 3 => lastThreeCalendarPeriods.Average(x => x.Quantity),
            BaselineMethod.SeasonalNaive12 when usable.Any(x => x.PeriodNumber == targetPeriod - 12)
                => usable.Single(x => x.PeriodNumber == targetPeriod - 12).Quantity,
            _ => null
        };
    }

    private static (decimal Mae, decimal Rmse, decimal Wape, decimal Bias) Metrics(
        IReadOnlyList<decimal> actual, IReadOnlyList<decimal> predicted)
    {
        var errors = actual.Zip(predicted, (a,p) => p-a).ToArray();
        var mae = errors.Average(x => Math.Abs(x));
        var rmse = (decimal)Math.Sqrt((double)errors.Average(x => x*x));
        var denominator = actual.Sum(x => Math.Abs(x));
        var wape = denominator == 0 ? (errors.All(x => x == 0) ? 0m : 1m) : errors.Sum(x => Math.Abs(x)) / denominator;
        var bias = actual.Sum() == 0 ? 0m : errors.Sum() / actual.Sum();
        return (mae, rmse, wape, bias);
    }
}
