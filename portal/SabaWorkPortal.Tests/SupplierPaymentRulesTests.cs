using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class SupplierPaymentRulesTests
{
    [Fact]
    public void CanAllocate_AllowsPartialPaymentWithinUnreservedBalance()
        => Assert.True(SupplierPaymentRules.CanAllocate(250m, 1000m, 300m));

    [Fact]
    public void CanAllocate_RejectsAmountAboveRemainingBalance()
        => Assert.False(SupplierPaymentRules.CanAllocate(701m, 1000m, 300m));

    [Fact]
    public void CanAllocate_RejectsZeroNegativeAndSubCentAmounts()
    {
        Assert.False(SupplierPaymentRules.CanAllocate(0m, 1000m, 0m));
        Assert.False(SupplierPaymentRules.CanAllocate(-1m, 1000m, 0m));
        Assert.False(SupplierPaymentRules.CanAllocate(1.001m, 1000m, 0m));
    }

    [Fact]
    public void CanAllocate_RejectsInvalidBalances()
    {
        Assert.False(SupplierPaymentRules.CanAllocate(10m, -1m, 0m));
        Assert.False(SupplierPaymentRules.CanAllocate(10m, 100m, -1m));
    }
}
