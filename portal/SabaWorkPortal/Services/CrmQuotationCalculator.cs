using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record CrmQuotationTotals(decimal Subtotal, decimal DiscountTotal, decimal TaxTotal, decimal FeesTotal, decimal GrandTotal);

public static class CrmQuotationCalculator
{
    public static CrmQuotationTotals Recalculate(CrmQuotation quotation)
    {
        ArgumentNullException.ThrowIfNull(quotation);
        if (!System.Text.RegularExpressions.Regex.IsMatch(quotation.CurrencyCode ?? "", "^[A-Z]{3}$"))
            throw new ArgumentException("A valid explicit ISO-style currency code is required.", nameof(quotation));
        if (quotation.Lines.Count == 0)
            throw new ArgumentException("A quotation must contain at least one line.", nameof(quotation));

        decimal subtotal = 0, discounts = 0, taxes = 0, fees = 0;
        foreach (var line in quotation.Lines.OrderBy(x => x.LineNumber))
        {
            if (line.LineNumber <= 0 || line.Quantity <= 0 || line.UnitPrice < 0 ||
                line.DiscountAmount < 0 || line.TaxAmount < 0 || line.FeesAmount < 0)
                throw new ArgumentOutOfRangeException(nameof(quotation), "Quotation line quantities and monetary values are invalid.");
            var gross = decimal.Round(line.Quantity * line.UnitPrice, 2, MidpointRounding.AwayFromZero);
            if (line.DiscountAmount > gross)
                throw new ArgumentOutOfRangeException(nameof(quotation), "A line discount cannot exceed its gross amount.");
            line.LineTotal = gross - line.DiscountAmount + line.TaxAmount + line.FeesAmount;
            subtotal += gross;
            discounts += line.DiscountAmount;
            taxes += line.TaxAmount;
            fees += line.FeesAmount;
        }

        quotation.Subtotal = subtotal;
        quotation.DiscountTotal = discounts;
        quotation.TaxTotal = taxes;
        quotation.FeesTotal = fees;
        quotation.GrandTotal = subtotal - discounts + taxes + fees;
        return new CrmQuotationTotals(subtotal, discounts, taxes, fees, quotation.GrandTotal);
    }
}
