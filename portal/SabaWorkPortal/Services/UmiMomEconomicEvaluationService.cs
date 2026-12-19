using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed class UmiMomEconomicEvaluationService
{
    public sealed record Inputs(
        decimal Revenue,
        decimal VariableMaterialCost,
        decimal VariableLaborCost,
        decimal VariableEnergyCost,
        decimal OtherVariableCost,
        decimal AttributableFixedCost,
        decimal OpportunityCost,
        decimal IncrementalFinanceCost,
        decimal ExpectedRiskLoss,
        decimal SharedOverheadDisclosure,
        decimal? Quantity,
        decimal? NetPresentValue,
        decimal? PeakCashDeficit,
        decimal? WorkingCapitalNeed);

    public sealed record Result(
        decimal ContributionMargin,
        decimal IncrementalNetValue,
        decimal BreakEvenQuantity,
        decimal MarginOfSafetyPercent,
        decimal? NetPresentValue,
        decimal? PeakCashDeficit,
        decimal? WorkingCapitalNeed);

    public Result Evaluate(Inputs input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var values = new[] { input.Revenue, input.VariableMaterialCost, input.VariableLaborCost,
            input.VariableEnergyCost, input.OtherVariableCost, input.AttributableFixedCost,
            input.OpportunityCost, input.IncrementalFinanceCost, input.ExpectedRiskLoss,
            input.SharedOverheadDisclosure };
        if (values.Any(x => x < 0)) throw new ArgumentOutOfRangeException(nameof(input), "Financial amounts cannot be negative.");
        if (input.Quantity is <= 0) throw new ArgumentOutOfRangeException(nameof(input), "Quantity must be positive when supplied.");
        if (input.NetPresentValue is < 0 || input.PeakCashDeficit is < 0 || input.WorkingCapitalNeed is < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Cash-flow metrics cannot be negative.");

        var variable = input.VariableMaterialCost + input.VariableLaborCost + input.VariableEnergyCost + input.OtherVariableCost;
        var contribution = input.Revenue - variable;
        var decisionRelevantFixed = input.AttributableFixedCost + input.OpportunityCost +
                                    input.IncrementalFinanceCost + input.ExpectedRiskLoss;
        var incrementalNet = contribution - decisionRelevantFixed;
        var unitContribution = input.Quantity is > 0 ? contribution / input.Quantity.Value : 0m;
        var breakEven = unitContribution > 0
            ? decimal.Round(decisionRelevantFixed / unitContribution, 4, MidpointRounding.AwayFromZero)
            : 0m;
        var safety = input.Quantity is > 0
            ? decimal.Round((input.Quantity.Value - breakEven) / input.Quantity.Value * 100m, 4, MidpointRounding.AwayFromZero)
            : 0m;

        // Shared overhead is disclosed for management visibility and is not deducted unless incremental and attributable.
        return new Result(contribution, incrementalNet, breakEven, safety,
            input.NetPresentValue, input.PeakCashDeficit, input.WorkingCapitalNeed);
    }
}
