using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceApprovalPolicyTests
{
    [Theory]
    [InlineData("creator", "approver", true)]
    [InlineData("creator", "creator", false)]
    [InlineData("creator", null, false)]
    [InlineData(null, "approver", false)]
    [InlineData("", "approver", false)]
    [InlineData("creator", "", false)]
    public void Approval_requires_a_distinct_known_actor(string? creator, string? approver, bool expected)
    {
        Assert.Equal(expected, FinanceApprovalPolicy.IsIndependentApprover(creator, approver));
    }
}