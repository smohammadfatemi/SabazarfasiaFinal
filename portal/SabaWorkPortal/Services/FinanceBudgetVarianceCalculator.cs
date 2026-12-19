using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record FinanceBudgetActual(
    int AccountId,
    int? CostCenterId,
    short PeriodNumber,
    string CurrencyCode,
    decimal Amount);

public sealed record FinanceBudgetVarianceRow(
    string AccountCode,
    string AccountName,
    FinanceAccountType AccountType,
    string CostCenterName,
    short PeriodNumber,
    string CurrencyCode,
    decimal BudgetAmount,
    decimal ActualAmount,
    decimal VarianceAmount,
    decimal ForecastAmount,
    bool IsFavorable);

public static class FinanceBudgetVarianceCalculator
{
    public static IReadOnlyList<FinanceBudgetVarianceRow> Calculate(
        IEnumerable<FinanceBudgetLine> budgetLines,
        IReadOnlyDictionary<int, FinanceAccount> accounts,
        IReadOnlyDictionary<int, FinanceCostCenter> costCenters,
        IEnumerable<FinanceBudgetActual> actuals)
    {
        var actualTotals = actuals.GroupBy(x => (x.AccountId, x.CostCenterId, x.PeriodNumber, Currency: x.CurrencyCode.ToUpperInvariant()))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        return budgetLines.Select(line =>
        {
            if (!accounts.TryGetValue(line.AccountId, out var account))
                throw new InvalidOperationException($"Budget line references unknown account {line.AccountId}.");

            var currency = line.CurrencyCode.ToUpperInvariant();
            var actual = line.CostCenterId is int costCenterId
                ? actualTotals.GetValueOrDefault((line.AccountId, (int?)costCenterId, line.PeriodNumber, Currency: currency))
                : actualTotals.Where(x => x.Key.AccountId == line.AccountId
                    && x.Key.PeriodNumber == line.PeriodNumber
                    && x.Key.Currency == currency).Sum(x => x.Value);
            var variance = account.AccountType == FinanceAccountType.Revenue
                ? actual - line.BudgetAmount
                : line.BudgetAmount - actual;
            var centerName = line.CostCenterId is int centerId && costCenters.TryGetValue(centerId, out var center)
                ? center.Name : "همه مراکز هزینه";
            return new FinanceBudgetVarianceRow(
                account.Code, account.Name, account.AccountType, centerName,
                line.PeriodNumber, line.CurrencyCode, line.BudgetAmount, actual,
                variance, line.ForecastAmount ?? actual, variance >= 0m);
        }).OrderBy(x => x.PeriodNumber).ThenBy(x => x.AccountCode, StringComparer.Ordinal).ToArray();
    }
}
