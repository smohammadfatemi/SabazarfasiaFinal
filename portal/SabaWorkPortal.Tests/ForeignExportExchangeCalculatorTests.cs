using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ForeignExportExchangeCalculatorTests
{
    [Fact]
    public void Remaining_UsesNetAllocationsAfterPartialReversals()
    {
        Assert.Equal(400m, ForeignExportExchangeCalculator.Remaining(1000m, 600m, 0m));
        Assert.Equal(600m, ForeignExportExchangeCalculator.Remaining(1000m, 600m, 200m));
    }

    [Fact]
    public void Reversible_ExcludesAmountsAlreadyReversed()
    {
        Assert.Equal(75m, ForeignExportExchangeCalculator.Reversible(100m, 25m));
        Assert.Equal(0m, ForeignExportExchangeCalculator.Reversible(100m, 100m));
    }

    [Fact]
    public void BaseAmount_RoundsOnceToFourDecimalsAwayFromZero()
    {
        Assert.Equal(4200051.6600m, ForeignExportExchangeCalculator.BaseAmount(100.00123m, 42000.0m));
        Assert.Equal(0.0002m, ForeignExportExchangeCalculator.BaseAmount(0.000000015m, 10000m));
    }

    [Fact]
    public void BaseAmount_RejectsNonPositiveInputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.BaseAmount(0m, 42000m));
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.BaseAmount(100m, 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.BaseAmount(-1m, 42000m));
    }
    [Fact]
    public void NetBankFeeBase_UsesUnreversedAllocationRatioAndSnapshotRate()
    {
        Assert.Equal(300.0000m, ForeignExportExchangeCalculator.NetBankFeeBase(10m, 100m, 25m, 40m));
        Assert.Equal(0m, ForeignExportExchangeCalculator.NetBankFeeBase(10m, 100m, 100m, 40m));
    }

    [Fact]
    public void NetBankFeeBase_RejectsInvalidAllocationOrRate()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.NetBankFeeBase(-1m, 100m, 0m, 40m));
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.NetBankFeeBase(1m, 0m, 0m, 40m));
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.NetBankFeeBase(1m, 100m, 101m, 40m));
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.NetBankFeeBase(1m, 100m, 0m, 0m));
    }    [Fact]
    public void BaseAmount_UsesApprovedRateAndRoundsOnceToFourDecimals()
    {
        Assert.Equal(30.8642m, ForeignExportExchangeCalculator.BaseAmount(12.34567m, 2.5m));
        Assert.Equal(12.3457m, ForeignExportExchangeCalculator.BaseAmount(12.34567m, 1m));
    }

    [Fact]
    public void BaseAmount_RejectsNonPositiveAmountOrRate()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.BaseAmount(0m, 1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => ForeignExportExchangeCalculator.BaseAmount(1m, 0m));
    }}
