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

    [Fact]
    public void SubmitterAndCoAuthorsCannotReviewTheirOwnSuggestion()
    {
        var item = new EmployeeSuggestion { SubmittedByUserId = "author" };
        item.Contributors.Add(new SuggestionContributor { UserId = "author" });
        item.Contributors.Add(new SuggestionContributor { UserId = "coauthor" });

        Assert.False(SuggestionWorkflow.IsEligibleForIndependentReview(item, "author"));
        Assert.False(SuggestionWorkflow.IsEligibleForIndependentReview(item, "coauthor"));
        Assert.True(SuggestionWorkflow.IsEligibleForIndependentReview(item, "independent-reviewer"));
        Assert.False(SuggestionWorkflow.IsEligibleForIndependentReview(item, ""));
    }

    [Fact]
    public void RewardApprovalRequiresIndependentFinanceVerifierAndCannotExceedProposal()
    {
        var item = new EmployeeSuggestion
        {
            Status = SuggestionStatus.BenefitVerified,
            SubmittedByUserId = "author",
            BenefitVerifiedByUserId = "finance-1"
        };
        item.Contributors.Add(new SuggestionContributor { UserId = "author" });

        Assert.False(SuggestionWorkflow.CanApproveReward(item, "finance-1", 100, 80));
        Assert.False(SuggestionWorkflow.CanApproveReward(item, "author", 100, 80));
        Assert.False(SuggestionWorkflow.CanApproveReward(item, "hr-1", 80, 100));
        Assert.True(SuggestionWorkflow.CanApproveReward(item, "hr-1", 100, 80));
    }

    [Fact]
    public void RewardPaymentMustBeIndependentFromApproverAndSubmitter()
    {
        var item = new EmployeeSuggestion
        {
            Status = SuggestionStatus.RewardPending,
            SubmittedByUserId = "author",
            BenefitVerifiedByUserId = "finance-1",
            RewardApprovedByUserId = "hr-1"
        };
        item.Contributors.Add(new SuggestionContributor { UserId = "author" });

        Assert.False(SuggestionWorkflow.CanConfirmRewardPayment(item, "author"));
        Assert.False(SuggestionWorkflow.CanConfirmRewardPayment(item, "finance-1"));
        Assert.False(SuggestionWorkflow.CanConfirmRewardPayment(item, "hr-1"));
        Assert.True(SuggestionWorkflow.CanConfirmRewardPayment(item, "finance-2"));
    }
}
