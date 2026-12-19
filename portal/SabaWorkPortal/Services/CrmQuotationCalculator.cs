using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class CrmQuotationCalculator
{
    private const decimal MaximumAmount = 9999999999999999.99m;

    public static void Recalculate(CrmQuotation quotation)
    {
        ArgumentNullException.ThrowIfNull(quotation);
        if (!Regex.IsMatch(quotation.CurrencyCode ?? "", "^[A-Z]{3}$"))
            throw new InvalidOperationException("A quotation must have an explicit three-letter currency code.");
        if (quotation.Lines.Count == 0)
            throw new InvalidOperationException("A quotation must contain at least one line.");

        var lineNumbers = new HashSet<int>();
        decimal subtotal = 0;
        decimal discounts = 0;
        decimal taxes = 0;
        decimal fees = 0;
        decimal grandTotal = 0;

        foreach (var line in quotation.Lines.OrderBy(x => x.LineNumber))
        {
            if (line.LineNumber <= 0 || !lineNumbers.Add(line.LineNumber))
                throw new InvalidOperationException("Quotation line numbers must be positive and unique.");
            if (line.Quantity <= 0 || line.UnitPrice < 0 || line.DiscountAmount < 0 || line.TaxAmount < 0 || line.FeesAmount < 0)
                throw new InvalidOperationException("Quotation quantities and monetary amounts are outside the allowed range.");
            if (line.UnitPrice > 0 && line.Quantity > MaximumAmount / line.UnitPrice)
                throw new InvalidOperationException("A quotation line exceeds the maximum supported amount.");

            var gross = RoundMoney(line.Quantity * line.UnitPrice);
            line.DiscountAmount = RoundMoney(line.DiscountAmount);
            line.TaxAmount = RoundMoney(line.TaxAmount);
            line.FeesAmount = RoundMoney(line.FeesAmount);
            if (line.DiscountAmount > gross)
                throw new InvalidOperationException("A line discount cannot exceed its gross amount.");

            line.LineTotal = Add(Add(gross - line.DiscountAmount, line.TaxAmount), line.FeesAmount);
            subtotal = Add(subtotal, gross);
            discounts = Add(discounts, line.DiscountAmount);
            taxes = Add(taxes, line.TaxAmount);
            fees = Add(fees, line.FeesAmount);
            grandTotal = Add(grandTotal, line.LineTotal);
        }

        quotation.Subtotal = subtotal;
        quotation.DiscountTotal = discounts;
        quotation.TaxTotal = taxes;
        quotation.FeesTotal = fees;
        quotation.GrandTotal = grandTotal;
    }

    private static decimal RoundMoney(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    private static decimal Add(decimal total, decimal amount)
    {
        if (amount < 0 || total > MaximumAmount - amount)
            throw new InvalidOperationException("The quotation total exceeds the maximum supported amount.");
        return RoundMoney(total + amount);
    }
}