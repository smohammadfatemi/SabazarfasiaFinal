namespace SabaWorkPortal.Services;

public static class SupplierPaymentRules
{
    public static bool CanAllocate(decimal amount, decimal invoiceTotal, decimal alreadyReserved)
    {
        if (amount <= 0m || invoiceTotal < 0m || alreadyReserved < 0m) return false;
        if (amount != decimal.Round(amount, 2, MidpointRounding.AwayFromZero)) return false;
        return amount <= invoiceTotal - alreadyReserved;
    }
}
