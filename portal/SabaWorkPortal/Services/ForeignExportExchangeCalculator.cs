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

    public static decimal NetBankFeeBase(decimal bankFeeAmount, decimal allocatedAmount, decimal reversedAmount, decimal rateToBaseSnapshot)
    {
        if (bankFeeAmount < 0m) throw new ArgumentOutOfRangeException(nameof(bankFeeAmount));
        if (allocatedAmount <= 0m) throw new ArgumentOutOfRangeException(nameof(allocatedAmount));
        if (reversedAmount < 0m || reversedAmount > allocatedAmount)
            throw new ArgumentOutOfRangeException(nameof(reversedAmount));
        if (rateToBaseSnapshot <= 0m) throw new ArgumentOutOfRangeException(nameof(rateToBaseSnapshot));
        var remainingRatio = (allocatedAmount - reversedAmount) / allocatedAmount;
        return decimal.Round(bankFeeAmount * remainingRatio * rateToBaseSnapshot, 4, MidpointRounding.AwayFromZero);
    }
    public static decimal BaseAmount(decimal allocatedAmount, decimal approvedRateToBase)
    {
        if (allocatedAmount <= 0m) throw new ArgumentOutOfRangeException(nameof(allocatedAmount));
        if (approvedRateToBase <= 0m) throw new ArgumentOutOfRangeException(nameof(approvedRateToBase));
        return decimal.Round(allocatedAmount * approvedRateToBase, 4, MidpointRounding.AwayFromZero);
    }
}
