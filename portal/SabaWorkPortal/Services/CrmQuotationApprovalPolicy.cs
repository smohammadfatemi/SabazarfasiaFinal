namespace SabaWorkPortal.Services;

public static class CrmQuotationApprovalPolicy
{
    public static bool CanApproveFinance(string financeApproverUserId, string? commercialApproverUserId)
        => !string.IsNullOrWhiteSpace(financeApproverUserId)
            && !string.IsNullOrWhiteSpace(commercialApproverUserId)
            && !string.Equals(financeApproverUserId, commercialApproverUserId, StringComparison.Ordinal);
}
