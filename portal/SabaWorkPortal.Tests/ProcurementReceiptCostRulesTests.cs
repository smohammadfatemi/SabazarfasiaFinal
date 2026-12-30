using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProcurementReceiptCostRulesTests
{
    [Fact]
    public void InventoryUnitCost_ExcludesRecoverableTaxAndAppliesProratedDiscount()
    {
        // PO: 10 units at 100, total line discount 20, VAT 18.
        // VAT is posted separately to the input-tax control account.
        var result = ProcurementReceiptCostRules.CalculateInventoryUnitCost(100m, 20m, 10m);

        Assert.Equal(98m, result);
    }

    [Fact]
    public void InventoryUnitCost_RejectsDiscountAboveGrossLineValue()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ProcurementReceiptCostRules.CalculateInventoryUnitCost(10m, 120m, 10m));
    }

    [Fact]
    public void InventoryUnitCost_RejectsInvalidOrderQuantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProcurementReceiptCostRules.CalculateInventoryUnitCost(100m, 0m, 0m));
    }
}
