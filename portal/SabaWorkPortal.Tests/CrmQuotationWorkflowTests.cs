using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmQuotationWorkflowTests
{
    [Fact]
    public void VisibilityAndApprovalPolicyEnforceOwnershipAndSeparationOfDuties()
    {
        var quotation = Draft("owner", "creator");
        Assert.True(CrmQuotationPolicy.CanView(quotation, "owner", false));
        Assert.True(CrmQuotationPolicy.CanView(quotation, "creator", false));
        Assert.False(CrmQuotationPolicy.CanView(quotation, "other", false));
        Assert.True(CrmQuotationPolicy.CanView(quotation, "admin", true));
        Assert.True(CrmQuotationPolicy.CanEditDraft(quotation, "owner", false));
        Assert.True(CrmQuotationPolicy.CanEditDraft(quotation, "creator", false));
        Assert.False(CrmQuotationPolicy.CanEditDraft(quotation, "other", false));

        quotation.Status = CrmQuotationStatus.PendingCommercialApproval;
        Assert.False(CrmQuotationPolicy.CanEditDraft(quotation, "owner", false));
        Assert.False(CrmQuotationPolicy.CanApprove(quotation, "creator", true,
            CrmQuotationApprovalType.Commercial, []));
        Assert.True(CrmQuotationPolicy.CanApprove(quotation, "commercial-admin", true,
            CrmQuotationApprovalType.Commercial, []));
        var commercialApproval = new CrmQuotationApproval
        {
            ApprovalType = CrmQuotationApprovalType.Commercial,
            ActorUserId = "commercial-admin"
        };
        quotation.Status = CrmQuotationStatus.PendingFinanceApproval;
        Assert.False(CrmQuotationPolicy.CanApprove(quotation, "commercial-admin", true,
            CrmQuotationApprovalType.Finance, [commercialApproval]));
        Assert.True(CrmQuotationPolicy.CanApprove(quotation, "finance-admin", true,
            CrmQuotationApprovalType.Finance, [commercialApproval]));
        Assert.False(CrmQuotationPolicy.CanApprove(quotation, "finance-admin", false,
            CrmQuotationApprovalType.Finance, [commercialApproval]));
    }

    [Fact]
    public void ApprovalWorkflowRequiresBothStagesAndRecordsRejectionTerminally()
    {
        var quotation = Draft("owner", "creator");
        Assert.Throws<InvalidOperationException>(() => CrmQuotationWorkflow.SubmitForApproval(quotation));
        quotation.Lines.Add(new CrmQuotationLine { LineNumber = 1, Quantity = 1, UnitPrice = 10 });
        CrmQuotationWorkflow.SubmitForApproval(quotation);
        Assert.Equal(CrmQuotationStatus.PendingCommercialApproval, quotation.Status);
        Assert.Throws<InvalidOperationException>(() => CrmQuotationWorkflow.RecordDecision(quotation,
            CrmQuotationApprovalType.Finance, CrmQuotationApprovalDecision.Approved));
        CrmQuotationWorkflow.RecordDecision(quotation, CrmQuotationApprovalType.Commercial,
            CrmQuotationApprovalDecision.Approved);
        Assert.Equal(CrmQuotationStatus.PendingFinanceApproval, quotation.Status);
        CrmQuotationWorkflow.RecordDecision(quotation, CrmQuotationApprovalType.Finance,
            CrmQuotationApprovalDecision.Approved);
        Assert.Equal(CrmQuotationStatus.Approved, quotation.Status);

        quotation.Status = CrmQuotationStatus.PendingCommercialApproval;
        CrmQuotationWorkflow.RecordDecision(quotation, CrmQuotationApprovalType.Commercial,
            CrmQuotationApprovalDecision.Rejected);
        Assert.Equal(CrmQuotationStatus.Rejected, quotation.Status);
    }

    [Fact]
    public void CustomerDispatchAndResponseRequireCorrectLifecycleOrder()
    {
        var quotation = Draft("owner", "creator");
        Assert.Throws<InvalidOperationException>(() => CrmQuotationWorkflow.MarkSentToCustomer(quotation));
        quotation.Status = CrmQuotationStatus.Approved;
        CrmQuotationWorkflow.MarkSentToCustomer(quotation);
        Assert.Equal(CrmQuotationStatus.SentToCustomer, quotation.Status);
        Assert.Throws<InvalidOperationException>(() => CrmQuotationWorkflow.MarkSentToCustomer(quotation));
        CrmQuotationWorkflow.RecordCustomerResponse(quotation, accepted: true);
        Assert.Equal(CrmQuotationStatus.Accepted, quotation.Status);
        Assert.True(CrmQuotationWorkflow.CanCreateRevision(quotation.Status));

        var rejected = Draft("owner", "creator");
        rejected.Status = CrmQuotationStatus.SentToCustomer;
        CrmQuotationWorkflow.RecordCustomerResponse(rejected, accepted: false);
        Assert.Equal(CrmQuotationStatus.Rejected, rejected.Status);
    }

    [Theory]
    [InlineData(CrmQuotationStatus.Approved, true)]
    [InlineData(CrmQuotationStatus.SentToCustomer, true)]
    [InlineData(CrmQuotationStatus.Rejected, true)]
    [InlineData(CrmQuotationStatus.Expired, true)]
    [InlineData(CrmQuotationStatus.Draft, false)]
    [InlineData(CrmQuotationStatus.PendingCommercialApproval, false)]
    [InlineData(CrmQuotationStatus.PendingFinanceApproval, false)]
    [InlineData(CrmQuotationStatus.Superseded, false)]
    public void RevisionPolicyAllowsOnlyFinalizedSourceStatuses(CrmQuotationStatus status, bool expected)
    {
        Assert.Equal(expected, CrmQuotationWorkflow.CanCreateRevision(status));
    }

    private static CrmQuotation Draft(string owner, string creator) => new()
    {
        CompanyId = 1,
        OwnerUserId = owner,
        CreatedByUserId = creator,
        Status = CrmQuotationStatus.Draft
    };
}