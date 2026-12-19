namespace SabaWorkPortal.Services;

public static class FinanceApprovalPolicy
{
    public static bool IsIndependentApprover(string? creatorUserId, string? approverUserId) =>
        !string.IsNullOrWhiteSpace(creatorUserId)
        && !string.IsNullOrWhiteSpace(approverUserId)
        && !string.Equals(creatorUserId, approverUserId, StringComparison.Ordinal);
}