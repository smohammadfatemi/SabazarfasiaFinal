namespace SabaWorkPortal.Services;

/// <summary>
/// Pure arithmetic for foreign-currency export obligations. Values are kept
/// at source precision; conversion snapshots are rounded once at persistence.
/// </summary>
public static class ForeignExportExchangeCalculator
{
    public static decimal NetAllocated(decimal grossAllocated, decimal reversed)
        => grossAllocated - reversed;

    public static decimal Remaining(decimal requiredAmount, decimal grossAllocated, decimal reversed)
        => requiredAmount - NetAllocated(grossAllocated, reversed);

    public static decimal Reversible(decimal allocatedAmount, decimal previouslyReversed)
        => allocatedAmount - previouslyReversed;

    public static decimal BaseAmount(decimal allocatedAmount, decimal approvedRateToBase)
    {
        if (allocatedAmount <= 0m) throw new ArgumentOutOfRangeException(nameof(allocatedAmount));
        if (approvedRateToBase <= 0m) throw new ArgumentOutOfRangeException(nameof(approvedRateToBase));
        return decimal.Round(allocatedAmount * approvedRateToBase, 4, MidpointRounding.AwayFromZero);
    }
}
