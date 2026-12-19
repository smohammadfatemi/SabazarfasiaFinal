using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record ManufacturingOperationCostInput(
    decimal LaborMinutes,
    decimal MachineMinutes,
    decimal DowntimeMinutes,
    decimal EnergyKwh);

public sealed record ManufacturingOperationCostLine(
    ProductionCostCategory Category,
    decimal Quantity,
    decimal UnitRate,
    decimal Amount,
    string CurrencyCode,
    int CostRateId,
    string Description);

public static class ManufacturingCostCalculator
{
    public static IReadOnlyList<ManufacturingOperationCostLine> Calculate(
        ManufacturingOperationCostInput input,
        IReadOnlyCollection<ManufacturingCostRate> effectiveRates,
        string operationCode,
        string operationName)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(effectiveRates);
        if (string.IsNullOrWhiteSpace(operationCode))
            throw new ArgumentException("\u06a9\u062f\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u0627\u0644\u0632\u0627\u0645\u06cc\u0020\u0627\u0633\u062a.", nameof(operationCode));
        if (string.IsNullOrWhiteSpace(operationName))
            throw new ArgumentException("\u0646\u0627\u0645\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u0627\u0644\u0632\u0627\u0645\u06cc\u0020\u0627\u0633\u062a.", nameof(operationName));

        if (input.LaborMinutes < 0 || input.MachineMinutes < 0 || input.DowntimeMinutes < 0 || input.EnergyKwh < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "\u0645\u0642\u0627\u062f\u06cc\u0631\u0020\u0632\u0645\u0627\u0646\u0020\u0648\u0020\u0627\u0646\u0631\u0698\u06cc\u0020\u0646\u0645\u06cc\u200c\u062a\u0648\u0627\u0646\u0646\u062f\u0020\u0645\u0646\u0641\u06cc\u0020\u0628\u0627\u0634\u0646\u062f.");

        var lines = new List<ManufacturingOperationCostLine>();
        var directBase = 0m;
        var currencies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        Add(ManufacturingCostRateType.DirectLaborPerMinute, input.LaborMinutes, ProductionCostCategory.Labor, "\u062f\u0633\u062a\u0645\u0632\u062f\u0020\u0645\u0633\u062a\u0642\u06cc\u0645", "\u062f\u0642\u06cc\u0642\u0647");
        Add(ManufacturingCostRateType.MachinePerMinute, input.MachineMinutes, ProductionCostCategory.Machine, "\u0647\u0632\u06cc\u0646\u0647\u0020\u0645\u0627\u0634\u06cc\u0646\u200c\u0622\u0644\u0627\u062a", "\u062f\u0642\u06cc\u0642\u0647");
        Add(ManufacturingCostRateType.DowntimePerMinute, input.DowntimeMinutes, ProductionCostCategory.Machine, "\u0647\u0632\u06cc\u0646\u0647\u0020\u062a\u0648\u0642\u0641\u0020\u062a\u0648\u0644\u06cc\u062f", "\u062f\u0642\u06cc\u0642\u0647");
        Add(ManufacturingCostRateType.EnergyPerKwh, input.EnergyKwh, ProductionCostCategory.Energy, "\u0647\u0632\u06cc\u0646\u0647\u0020\u0627\u0646\u0631\u0698\u06cc", "\u06a9\u06cc\u0644\u0648\u0648\u0627\u062a\u200c\u0633\u0627\u0639\u062a");

        var overhead = GetOptionalRate(ManufacturingCostRateType.OverheadPercent);
        if (directBase > 0 && overhead is null)
            throw new InvalidOperationException("\u0628\u0631\u0627\u06cc\u0020\u0645\u062d\u0627\u0633\u0628\u0647\u0020\u0633\u0631\u0628\u0627\u0631\u060c\u0020\u0646\u0631\u062e\u0020\u0633\u0631\u0628\u0627\u0631\u0020\u0645\u0635\u0648\u0628\u0020\u0628\u0631\u0627\u06cc\u0020\u062a\u0627\u0631\u06cc\u062e\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u062b\u0628\u062a\u0020\u0646\u0634\u062f\u0647\u0020\u0627\u0633\u062a.");

        if (overhead is not null && directBase > 0)
        {
            ValidateRate(overhead);
            currencies.Add(overhead.CurrencyCode.Trim().ToUpperInvariant());
            var amount = decimal.Round(directBase * overhead.UnitRate / 100m, 2, MidpointRounding.AwayFromZero);
            lines.Add(new ManufacturingOperationCostLine(
                ProductionCostCategory.Overhead, directBase, overhead.UnitRate, amount,
                overhead.CurrencyCode.Trim().ToUpperInvariant(), overhead.Id,
                $"\u0633\u0631\u0628\u0627\u0631 {overhead.UnitRate:N4}% \u0628\u0631\u0627\u06cc\u0020\u0639\u0645\u0644\u06cc\u0627\u062a {operationCode}"));
        }

        if (currencies.Count > 1)
            throw new InvalidOperationException("\u0627\u0631\u0632\u0020\u0646\u0631\u062e\u200c\u0647\u0627\u06cc\u0020\u0647\u0632\u06cc\u0646\u0647\u0020\u0628\u0627\u06cc\u062f\u0020\u06cc\u06a9\u0633\u0627\u0646\u0020\u0628\u0627\u0634\u0646\u062f.");

        return lines;

        ManufacturingCostRate? GetOptionalRate(ManufacturingCostRateType type)
        {
            var matches = effectiveRates.Where(x => x.RateType == type).ToArray();
            if (matches.Length > 1)
                throw new InvalidOperationException($"\u0628\u0631\u0627\u06cc\u0020\u0646\u0631\u062e\u0020{type}\u0020\u0628\u06cc\u0634\u0020\u0627\u0632\u0020\u06cc\u06a9\u0020\u0646\u0631\u062e\u0020\u0645\u0624\u062b\u0631\u0020\u062b\u0628\u062a\u0020\u0634\u062f\u0647\u0020\u0627\u0633\u062a.");
            return matches.SingleOrDefault();
        }

        void Add(ManufacturingCostRateType type, decimal quantity, ProductionCostCategory category, string label, string unit)
        {
            if (quantity == 0) return;
            var rate = GetOptionalRate(type) ?? throw new InvalidOperationException($"\u0646\u0631\u062e\u0020\u00ab{label}\u00bb\u0020\u0628\u0631\u0627\u06cc\u0020\u0627\u06cc\u0646\u0020\u0639\u0645\u0644\u06cc\u0627\u062a\u0020\u062b\u0628\u062a\u0020\u0646\u0634\u062f\u0647\u0020\u0627\u0633\u062a\u061b\u0020\u0646\u0631\u062e\u0020\u0645\u0635\u0648\u0628\u0020\u0631\u0627\u0020\u0628\u0631\u0631\u0633\u06cc\u0020\u06a9\u0646\u06cc\u062f.");
            ValidateRate(rate);
            var currency = rate.CurrencyCode.Trim().ToUpperInvariant();
            currencies.Add(currency);
            var amount = decimal.Round(quantity * rate.UnitRate, 2, MidpointRounding.AwayFromZero);
            directBase += amount;
            lines.Add(new ManufacturingOperationCostLine(category, quantity, rate.UnitRate, amount, currency, rate.Id,
                $"{label} {operationCode} - {operationName} ({quantity:N3} {unit} x {rate.UnitRate:N6})"));
        }
    }

    public static IReadOnlyList<ManufacturingCostRate> SelectEffectiveRates(
        IReadOnlyCollection<ManufacturingCostRate> rateHistory,
        DateTime operationStartedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(rateHistory);
        var eligible = rateHistory.Where(x => x.EffectiveFromUtc <= operationStartedAtUtc).ToArray();
        var selected = new List<ManufacturingCostRate>();
        foreach (var group in eligible.GroupBy(x => x.RateType))
        {
            var latestDate = group.Max(x => x.EffectiveFromUtc);
            var latest = group.Where(x => x.EffectiveFromUtc == latestDate).ToArray();
            if (latest.Length != 1)
                throw new InvalidOperationException("\u0646\u0631\u062e \u0645\u0624\u062b\u0631 \u062a\u06a9\u0631\u0627\u0631\u06cc \u0628\u0631\u0627\u06cc \u06cc\u06a9 \u062a\u0627\u0631\u06cc\u062e \u0639\u0645\u0644\u06cc\u0627\u062a \u062b\u0628\u062a \u0634\u062f\u0647 \u0627\u0633\u062a.");
            selected.Add(latest[0]);
        }
        return selected;
    }
    private static void ValidateRate(ManufacturingCostRate rate)
    {
        if ((rate.RateType == ManufacturingCostRateType.OverheadPercent ? rate.UnitRate < 0 : rate.UnitRate <= 0) ||
            string.IsNullOrWhiteSpace(rate.CurrencyCode) || rate.CurrencyCode.Trim().Length != 3 || !rate.CurrencyCode.Trim().All(char.IsAsciiLetter))
            throw new InvalidOperationException($"\u0646\u0631\u062e\u0020{rate.RateType}\u0020\u0628\u0627\u06cc\u062f\u0020\u0645\u062b\u0628\u062a\u0020\u0648\u0020\u062f\u0631\u0020\u0628\u0627\u0632\u0647\u0020\u0645\u062c\u0627\u0632\u0020\u0628\u0627\u0634\u062f.");
        if (rate.RateType == ManufacturingCostRateType.OverheadPercent && rate.UnitRate > 1000m)
            throw new InvalidOperationException("\u0645\u0628\u0644\u063a\u0020\u0633\u0631\u0628\u0627\u0631\u0020\u0645\u062d\u0627\u0633\u0628\u0647\u200c\u0634\u062f\u0647\u0020\u0627\u0632\u0020\u0633\u0642\u0641\u0020\u0645\u062c\u0627\u0632\u0020\u0628\u06cc\u0634\u062a\u0631\u0020\u0627\u0633\u062a.");
    }
}
