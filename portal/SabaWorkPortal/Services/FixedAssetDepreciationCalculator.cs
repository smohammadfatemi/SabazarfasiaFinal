using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class FixedAssetDepreciationCalculator
{
    public static decimal CalculateMonthly(
        decimal acquisitionCost,
        decimal residualValue,
        decimal accumulatedDepreciation,
        int usefulLifeMonths,
        FinanceDepreciationMethod method) =>
        CalculateMonthly(acquisitionCost, residualValue, accumulatedDepreciation,
            usefulLifeMonths, method, null);

    public static decimal CalculateMonthly(
        decimal acquisitionCost,
        decimal residualValue,
        decimal accumulatedDepreciation,
        int usefulLifeMonths,
        FinanceDepreciationMethod method,
        decimal? annualRatePercent)
    {
        if (acquisitionCost <= 0m) throw new ArgumentOutOfRangeException(nameof(acquisitionCost));
        if (residualValue < 0m || residualValue >= acquisitionCost)
            throw new ArgumentOutOfRangeException(nameof(residualValue));
        if (accumulatedDepreciation < 0m || accumulatedDepreciation > acquisitionCost - residualValue)
            throw new ArgumentOutOfRangeException(nameof(accumulatedDepreciation));
        if (usefulLifeMonths <= 0) throw new ArgumentOutOfRangeException(nameof(usefulLifeMonths));
        if (annualRatePercent is < 0m or > 100m)
            throw new ArgumentOutOfRangeException(nameof(annualRatePercent));
        if (method == FinanceDepreciationMethod.DecliningBalance && annualRatePercent is <= 0m)
            throw new ArgumentOutOfRangeException(nameof(annualRatePercent));

        var depreciableAmount = acquisitionCost - residualValue;
        var remaining = depreciableAmount - accumulatedDepreciation;
        if (remaining <= 0m) return 0m;

        var calculated = method switch
        {
            FinanceDepreciationMethod.StraightLine => depreciableAmount / usefulLifeMonths,
            FinanceDepreciationMethod.DecliningBalance => annualRatePercent is decimal rate
                ? (acquisitionCost - accumulatedDepreciation) * rate / 100m / 12m
                : (acquisitionCost - accumulatedDepreciation) * 2m / usefulLifeMonths,
            FinanceDepreciationMethod.UnitsOfProduction => throw new NotSupportedException(
                "Units-of-production depreciation requires recorded production quantities."),
            _ => throw new ArgumentOutOfRangeException(nameof(method))
        };

        return decimal.Round(Math.Min(remaining, Math.Max(0m, calculated)), 4, MidpointRounding.AwayFromZero);
    }
}
