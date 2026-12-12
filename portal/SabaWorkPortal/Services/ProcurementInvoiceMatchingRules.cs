using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record SupplierInvoiceLineMatchResult(bool IsMatched, decimal LineTotal, string Reason);

public static class ProcurementInvoiceMatchingRules
{
    public static SupplierInvoiceLineMatchResult Evaluate(
        PurchaseOrderLine orderLine,
        decimal invoiceQuantity,
        decimal invoiceUnitPrice,
        decimal invoiceDiscount,
        decimal invoiceTax,
        decimal qualityReleasedOrAcceptedQuantity,
        decimal previouslyInvoicedQuantity)
    {
        if (orderLine.OrderedQuantity <= 0m || invoiceQuantity <= 0m ||
            invoiceUnitPrice < 0m || invoiceDiscount < 0m || invoiceTax < 0m)
            return new(false, 0m, "Invoice line quantity or amounts are invalid.");

        var available = Math.Max(0m, qualityReleasedOrAcceptedQuantity - previouslyInvoicedQuantity);
        if (invoiceQuantity > available)
            return new(false, 0m, $"Invoice quantity {invoiceQuantity} exceeds the accepted balance {available}.");

        var expectedDiscount = decimal.Round(orderLine.DiscountAmount * invoiceQuantity / orderLine.OrderedQuantity, 2, MidpointRounding.AwayFromZero);
        var expectedTax = decimal.Round(orderLine.TaxAmount * invoiceQuantity / orderLine.OrderedQuantity, 2, MidpointRounding.AwayFromZero);
        var expectedTotal = decimal.Round(orderLine.UnitPrice * invoiceQuantity - expectedDiscount + expectedTax, 2, MidpointRounding.AwayFromZero);
        var invoiceTotal = decimal.Round(invoiceUnitPrice * invoiceQuantity - invoiceDiscount + invoiceTax, 2, MidpointRounding.AwayFromZero);

        if (invoiceTotal < 0m)
            return new(false, invoiceTotal, "Invoice line total cannot be negative.");
        if (Math.Abs(invoiceUnitPrice - orderLine.UnitPrice) > 0.000001m ||
            Math.Abs(invoiceDiscount - expectedDiscount) > 0.01m ||
            Math.Abs(invoiceTax - expectedTax) > 0.01m ||
            Math.Abs(invoiceTotal - expectedTotal) > 0.01m)
            return new(false, invoiceTotal, "Invoice price, discount or tax differs from the approved purchase order snapshot.");

        return new(true, invoiceTotal, "");
    }
}