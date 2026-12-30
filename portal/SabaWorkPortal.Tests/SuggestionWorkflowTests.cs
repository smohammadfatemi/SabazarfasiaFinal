using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class SuggestionWorkflowTests
{
    [Fact]
    public void AllowsOnlyDefinedLifecycleTransitions()
    {
        Assert.True(SuggestionWorkflow.CanTransition(SuggestionStatus.Submitted, SuggestionStatus.UnderReview));
        Assert.True(SuggestionWorkflow.CanTransition(SuggestionStatus.UnderReview, SuggestionStatus.Pilot));
        Assert.False(SuggestionWorkflow.CanTransition(SuggestionStatus.Submitted, SuggestionStatus.Implemented));
        Assert.False(SuggestionWorkflow.CanTransition(SuggestionStatus.Rejected, SuggestionStatus.Approved));
    }

    [Fact]
    public void RequiresIndependentFinanceVerificationBeforeRewardApproval()
    {
        Assert.True(SuggestionWorkflow.CanTransition(SuggestionStatus.Pilot, SuggestionStatus.BenefitVerification));
        Assert.True(SuggestionWorkflow.CanTransition(SuggestionStatus.BenefitVerification, SuggestionStatus.BenefitVerified));
        Assert.False(SuggestionWorkflow.CanTransition(SuggestionStatus.Pilot, SuggestionStatus.RewardPending));
        Assert.False(SuggestionWorkflow.CanTransition(SuggestionStatus.BenefitVerified, SuggestionStatus.Implemented));
    }

    [Fact]
    public void RequiresRewardSettlementBeforeImplementationAndClosure()
    {
        Assert.True(SuggestionWorkflow.CanTransition(SuggestionStatus.BenefitVerified, SuggestionStatus.RewardPending));
        Assert.True(SuggestionWorkflow.CanTransition(SuggestionStatus.RewardPending, SuggestionStatus.Implemented));
        Assert.True(SuggestionWorkflow.CanTransition(SuggestionStatus.Implemented, SuggestionStatus.Closed));
        Assert.False(SuggestionWorkflow.CanTransition(SuggestionStatus.RewardPending, SuggestionStatus.Closed));
    }

    [Fact]
    public void TransitionAddsImmutableAuditEventAndUpdatesActor()
    {
        var item = new EmployeeSuggestion { CompanyId = 7, Status = SuggestionStatus.Submitted };
        SuggestionWorkflow.Transition(item, SuggestionStatus.UnderReview, "reviewer-1", "بررسی آغاز شد", DateTime.UtcNow);
        var audit = Assert.Single(item.Events);
        Assert.Equal(7, audit.CompanyId);
        Assert.Equal("reviewer-1", audit.ActorUserId);
        Assert.Equal("Status:UnderReview", audit.EventType);
        Assert.Equal("reviewer-1", item.LastUpdatedByUserId);
    }

    [Theory]
    [InlineData(100, 25, 75)]
    [InlineData(0, 0, 0)]
    [InlineData(10, 20, -10)]
    public void CalculatesNetBenefitFromVerifiedGrossAndImplementationCost(decimal gross, decimal cost, decimal expected)
        => Assert.Equal(expected, SuggestionWorkflow.CalculateNetBenefit(gross, cost));

    [Fact]
    public void RejectsNegativeBenefitInputs()
        => Assert.Throws<ArgumentOutOfRangeException>(() => SuggestionWorkflow.CalculateNetBenefit(-1, 0));
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Transition_RejectsMissingAuditActor(string? actorUserId)
    {
        var item = new EmployeeSuggestion { CompanyId = 7, Status = SuggestionStatus.Submitted };

        Assert.Throws<ArgumentException>(() =>
            SuggestionWorkflow.Transition(item, SuggestionStatus.UnderReview, actorUserId!, null, DateTime.UtcNow));

        Assert.Equal(SuggestionStatus.Submitted, item.Status);
        Assert.Empty(item.Events);
    }

}
