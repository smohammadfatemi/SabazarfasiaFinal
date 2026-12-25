using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class SuggestionWorkflow
{
    public static bool CanTransition(SuggestionStatus current, SuggestionStatus next) => (current, next) switch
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

    public static void Transition(EmployeeSuggestion suggestion, SuggestionStatus next, string actorUserId, string? details, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorUserId);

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
