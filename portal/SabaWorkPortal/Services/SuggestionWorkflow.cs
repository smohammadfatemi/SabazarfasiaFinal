using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class SuggestionWorkflow
{
    public static bool CanTransition(SuggestionStatus current, SuggestionStatus next) =>
        (current, next) switch
        {
            (SuggestionStatus.Submitted, SuggestionStatus.UnderReview) => true,
            (SuggestionStatus.UnderReview, SuggestionStatus.NeedsRevision or SuggestionStatus.Approved or SuggestionStatus.Pilot or SuggestionStatus.Rejected or SuggestionStatus.Duplicate) => true,
            (SuggestionStatus.NeedsRevision, SuggestionStatus.Submitted) => true,
            (SuggestionStatus.Approved, SuggestionStatus.Pilot) => true,
            (SuggestionStatus.Pilot, SuggestionStatus.BenefitVerification or SuggestionStatus.Approved) => true,
            (SuggestionStatus.BenefitVerification, SuggestionStatus.BenefitVerified or SuggestionStatus.Pilot) => true,
            (SuggestionStatus.BenefitVerified, SuggestionStatus.RewardPending) => true,
            (SuggestionStatus.RewardPending, SuggestionStatus.Implemented) => true,
            (SuggestionStatus.Implemented, SuggestionStatus.Closed) => true,
            _ => false
        };

    public static bool IsEligibleForIndependentReview(EmployeeSuggestion suggestion, string actorUserId)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        if (string.IsNullOrWhiteSpace(actorUserId)) return false;
        if (string.Equals(suggestion.SubmittedByUserId, actorUserId, StringComparison.Ordinal)) return false;
        return !suggestion.Contributors.Any(x => string.Equals(x.UserId, actorUserId, StringComparison.Ordinal));
    }

    public static bool CanApproveReward(EmployeeSuggestion suggestion, string actorUserId,
        decimal proposedReward, decimal approvedReward)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        return IsEligibleForIndependentReview(suggestion, actorUserId)
            && suggestion.Status == SuggestionStatus.BenefitVerified
            && suggestion.BenefitVerifiedByUserId is not null
            && !string.Equals(suggestion.BenefitVerifiedByUserId, actorUserId, StringComparison.Ordinal)
            && proposedReward >= 0
            && approvedReward >= 0
            && approvedReward <= proposedReward;
    }

    public static bool CanConfirmRewardPayment(EmployeeSuggestion suggestion, string actorUserId)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        return IsEligibleForIndependentReview(suggestion, actorUserId)
            && suggestion.Status == SuggestionStatus.RewardPending
            && !string.IsNullOrWhiteSpace(suggestion.RewardApprovedByUserId)
            && !string.Equals(suggestion.RewardApprovedByUserId, actorUserId, StringComparison.Ordinal)
            && !string.Equals(suggestion.BenefitVerifiedByUserId, actorUserId, StringComparison.Ordinal);
    }

    public static void Transition(EmployeeSuggestion suggestion, SuggestionStatus next,
        string actorUserId, string? details, DateTime nowUtc)
    {
        if (!CanTransition(suggestion.Status, next))
            throw new InvalidOperationException($"Invalid suggestion transition: {suggestion.Status} -> {next}.");
        suggestion.Status = next;
        suggestion.LastUpdatedByUserId = actorUserId;
        suggestion.UpdatedAtUtc = nowUtc;
        suggestion.Events.Add(new SuggestionEvent
        {
            CompanyId = suggestion.CompanyId,
            ActorUserId = actorUserId,
            EventType = $"Status:{next}",
            Details = details,
            OccurredAtUtc = nowUtc
        });
    }

    public static decimal CalculateNetBenefit(decimal grossBenefit, decimal implementationCost)
    {
        if (grossBenefit < 0) throw new ArgumentOutOfRangeException(nameof(grossBenefit));
        if (implementationCost < 0) throw new ArgumentOutOfRangeException(nameof(implementationCost));
        return grossBenefit - implementationCost;
    }
}
