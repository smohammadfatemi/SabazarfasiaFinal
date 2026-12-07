using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CrmQuotationApprovalPolicyTests
{
    [Fact]
    public void FinanceApproval_RequiresDifferentApprover()
    {
        Assert.True(CrmQuotationApprovalPolicy.CanApproveFinance("finance-user", "commercial-user"));
        Assert.False(CrmQuotationApprovalPolicy.CanApproveFinance("same-user", "same-user"));
    }

    [Fact]
    public void FinanceApproval_RequiresBothIdentities()
    {
        Assert.False(CrmQuotationApprovalPolicy.CanApproveFinance("", "commercial-user"));
        Assert.False(CrmQuotationApprovalPolicy.CanApproveFinance("finance-user", null));
        Assert.False(CrmQuotationApprovalPolicy.CanApproveFinance("finance-user", ""));
    }

    [Fact]
    public void FinanceApproval_UsesOrdinalIdentityComparison()
    {
        Assert.True(CrmQuotationApprovalPolicy.CanApproveFinance("UserA", "usera"));
    }
}
