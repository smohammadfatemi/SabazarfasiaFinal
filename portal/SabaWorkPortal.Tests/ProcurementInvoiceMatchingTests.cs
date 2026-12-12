using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProcurementInvoiceMatchingTests
{
    private static PurchaseOrderLine OrderLine() => new()
    {
        OrderedQuantity = 10m,
        UnitPrice = 100m,
        DiscountAmount = 20m,
        TaxAmount = 18m
    };

    [Fact]
    public void ExactInvoiceLineWithinReleasedQuantity_Matches()
    {
        var result = ProcurementInvoiceMatchingRules.Evaluate(
            OrderLine(), 5m, 100m, 10m, 9m, 8m, 2m);
        Assert.True(result.IsMatched);
        Assert.Equal(499m, result.LineTotal);
        Assert.Equal("", result.Reason);
    }

    [Fact]
    public void InvoiceQuantityAboveReleasedBalance_DoesNotMatch()
    {
        var result = ProcurementInvoiceMatchingRules.Evaluate(
            OrderLine(), 7m, 100m, 14m, 12.60m, 8m, 2m);
        Assert.False(result.IsMatched);
        Assert.Contains("accepted balance", result.Reason);
    }

    [Fact]
    public void InvoiceUnitPriceDifferentFromApprovedOrder_DoesNotMatch()
    {
        var result = ProcurementInvoiceMatchingRules.Evaluate(
            OrderLine(), 5m, 101m, 10m, 9m, 8m, 2m);
        Assert.False(result.IsMatched);
        Assert.Contains("purchase order snapshot", result.Reason);
    }

    [Fact]
    public void NegativeInvoiceLineTotal_DoesNotMatch()
    {
        var result = ProcurementInvoiceMatchingRules.Evaluate(
            OrderLine(), 1m, 100m, 120m, 0m, 10m, 0m);
        Assert.False(result.IsMatched);
        Assert.Contains("cannot be negative", result.Reason);
    }
}