using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.ForeignTrade;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ForeignExportCostApprovalTests
{
    [Theory]
    [InlineData(ForeignExportCostStatus.Draft, false, false)]
    [InlineData(ForeignExportCostStatus.Draft, true, true)]
    [InlineData(ForeignExportCostStatus.Approved, true, false)]
    [InlineData(ForeignExportCostStatus.Voided, true, false)]
    [InlineData(ForeignExportCostStatus.Voided, false, false)]
    public void ApprovalRequiresDraftAndSupportingEvidence(
        ForeignExportCostStatus status, bool hasEvidence, bool expected)
    {
        Assert.Equal(expected, CostsModel.CanApproveCost(status, hasEvidence));
    }
}
