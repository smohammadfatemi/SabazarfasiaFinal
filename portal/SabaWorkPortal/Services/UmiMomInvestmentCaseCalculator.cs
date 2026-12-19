using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

/// <summary>Maps persisted industrial investment assumptions into the validated calculation engine.</summary>
public sealed class UmiMomInvestmentCaseCalculator(UmiMomProjectFeasibilityService engine)
{
    public UmiMomProjectFeasibilityService.Result Evaluate(UmiMomInvestmentCase investmentCase)
    {
        ArgumentNullException.ThrowIfNull(investmentCase);
        if (investmentCase.HorizonPeriods < 2)
            throw new ArgumentException("Investment horizon must contain at least two periods.", nameof(investmentCase));
        if (investmentCase.Scenarios.Count == 0)
            throw new ArgumentException("At least one explicit scenario is required.", nameof(investmentCase));

        var scenarios = investmentCase.Scenarios.Select(scenario =>
        {
            var periods = scenario.Periods.OrderBy(x => x.PeriodNumber).ToArray();
            if (periods.Length != investmentCase.HorizonPeriods ||
                periods.Where((period, index) => period.PeriodNumber != index + 1).Any())
                throw new ArgumentException($"Scenario {scenario.ScenarioCode} must contain exactly {investmentCase.HorizonPeriods} consecutive periods.", nameof(investmentCase));
            return new UmiMomProjectFeasibilityService.ScenarioInput(
                scenario.ScenarioCode,
                scenario.Probability,
                periods.Select(x => x.NetCashFlow).ToArray());
        }).ToArray();

        return engine.Evaluate(scenarios, investmentCase.DiscountRatePerPeriod,
            investmentCase.CvarConfidence, investmentCase.OpeningAvailableCash);
    }
}
