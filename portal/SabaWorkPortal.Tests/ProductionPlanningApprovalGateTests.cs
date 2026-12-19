using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProductionPlanningApprovalGateTests
{
    private static PlanningApprovalEvidence Ready => new(0, 0m, 0m, 0, 0, 3, 3, true);

    [Fact]
    public void AllowsApprovalOnlyWhenAllGatesPass()
    {
        var result = ProductionPlanningApprovalGate.Evaluate(Ready);
        Assert.True(result.CanApprove);
        Assert.Empty(result.Blockers);
    }

    [Theory]
    [InlineData(1, 0, 0, 0, 0, 3, 3, true)]
    [InlineData(0, 1, 0, 0, 0, 3, 3, true)]
    [InlineData(0, 0, 1, 0, 0, 3, 3, true)]
    [InlineData(0, 0, 0, 1, 0, 3, 3, true)]
    [InlineData(0, 0, 0, 0, 1, 3, 3, true)]
    [InlineData(0, 0, 0, 0, 0, 3, 2, true)]
    [InlineData(0, 0, 0, 0, 0, 3, 3, false)]
    [InlineData(0, 0, 0, 0, 0, 0, 0, true)]
    public void BlocksApprovalWhenAnyRequiredGateFails(
        int shortageCount, decimal shortageQuantity, decimal overload,
        int unscheduled, int missingRouting, int plannedLines, int coveredLines, bool approvedBom)
    {
        var evidence = new PlanningApprovalEvidence(shortageCount, shortageQuantity, overload,
            unscheduled, missingRouting, plannedLines, coveredLines, approvedBom);
        var result = ProductionPlanningApprovalGate.Evaluate(evidence);
        Assert.False(result.CanApprove);
        Assert.NotEmpty(result.Blockers);
    }
}
