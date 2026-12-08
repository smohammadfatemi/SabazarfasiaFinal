using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class CrmQuotationWorkflow
{
    public static void SubmitForApproval(CrmQuotation quotation)
    {
        ArgumentNullException.ThrowIfNull(quotation);
        if (quotation.Status != CrmQuotationStatus.Draft)
            throw new InvalidOperationException("Only draft quotations can be submitted for approval.");
        if (quotation.Lines.Count == 0)
            throw new InvalidOperationException("A quotation must contain at least one line.");
        quotation.Status = CrmQuotationStatus.PendingCommercialApproval;
    }

    public static void RecordDecision(CrmQuotation quotation, CrmQuotationApprovalType type,
        CrmQuotationApprovalDecision decision)
    {
        ArgumentNullException.ThrowIfNull(quotation);
        var expectedStatus = type switch
        {
            CrmQuotationApprovalType.Commercial => CrmQuotationStatus.PendingCommercialApproval,
            CrmQuotationApprovalType.Finance => CrmQuotationStatus.PendingFinanceApproval,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
        if (quotation.Status != expectedStatus)
            throw new InvalidOperationException("The quotation is not waiting for this approval stage.");
        quotation.Status = decision == CrmQuotationApprovalDecision.Rejected
            ? CrmQuotationStatus.Rejected
            : type == CrmQuotationApprovalType.Commercial
                ? CrmQuotationStatus.PendingFinanceApproval
                : CrmQuotationStatus.Approved;
    }

    public static void MarkSentToCustomer(CrmQuotation quotation)
    {
        ArgumentNullException.ThrowIfNull(quotation);
        if (quotation.Status != CrmQuotationStatus.Approved)
            throw new InvalidOperationException("Only an approved quotation can be sent to the customer.");
        quotation.Status = CrmQuotationStatus.SentToCustomer;
    }

    public static void RecordCustomerResponse(CrmQuotation quotation, bool accepted)
    {
        ArgumentNullException.ThrowIfNull(quotation);
        if (quotation.Status != CrmQuotationStatus.SentToCustomer)
            throw new InvalidOperationException("A customer response can only be recorded after the quotation is sent.");
        quotation.Status = accepted ? CrmQuotationStatus.Accepted : CrmQuotationStatus.Rejected;
    }

    public static bool CanCreateRevision(CrmQuotationStatus status) => status is
        CrmQuotationStatus.Approved or CrmQuotationStatus.SentToCustomer or
        CrmQuotationStatus.Accepted or CrmQuotationStatus.Rejected or CrmQuotationStatus.Expired;
}

public static class CrmQuotationPolicy
{
    public static bool CanView(CrmQuotation quotation, string userId, bool isAdministrator) =>
        isAdministrator || quotation.OwnerUserId == userId || quotation.CreatedByUserId == userId;

    public static bool CanSubmit(CrmQuotation quotation, string userId, bool isAdministrator) =>
        CanView(quotation, userId, isAdministrator) && quotation.Status == CrmQuotationStatus.Draft && quotation.Lines.Count > 0;

    public static bool CanEditDraft(CrmQuotation quotation, string userId, bool isAdministrator) =>
        CanView(quotation, userId, isAdministrator) && quotation.Status == CrmQuotationStatus.Draft;

    public static bool CanApprove(CrmQuotation quotation, string actorUserId, bool isAdministrator,
        CrmQuotationApprovalType type, IReadOnlyCollection<CrmQuotationApproval> approvals)
    {
        if (!isAdministrator || actorUserId == quotation.OwnerUserId || actorUserId == quotation.CreatedByUserId)
            return false;
        var requiredStatus = type == CrmQuotationApprovalType.Commercial
            ? CrmQuotationStatus.PendingCommercialApproval
            : CrmQuotationStatus.PendingFinanceApproval;
        if (quotation.Status != requiredStatus || approvals.Any(item => item.ApprovalType == type))
            return false;
        return type != CrmQuotationApprovalType.Finance ||
            approvals.All(item => item.ApprovalType != CrmQuotationApprovalType.Commercial || item.ActorUserId != actorUserId);
    }

    public static bool CanCreateRevision(CrmQuotation quotation, string userId, bool isAdministrator) =>
        CanView(quotation, userId, isAdministrator) && CrmQuotationWorkflow.CanCreateRevision(quotation.Status);
}