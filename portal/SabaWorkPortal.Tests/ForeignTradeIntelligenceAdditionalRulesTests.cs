using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.ForeignTrade;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ForeignTradeIntelligenceAdditionalRulesTests
{
    [Fact]
    public void Analyze_FlagsActiveOrderWithoutExportLicense()
    {
        var orders = new[]
        {
            new ForeignExportOrderListItem(1, "EX-100", "SO-100", "UAE", "Jebel Ali", "",
                ForeignExportOrderStatus.ReadyForShipment, "آماده ارسال")
        };

        var result = ForeignTradeIntelligenceService.Analyze(
            orders, [], [], [], new DateOnly(2026, 12, 31));

        Assert.Contains(result, x => x.Severity == "warning" && x.Target == "#export-orders");
    }

    [Fact]
    public void Analyze_FlagsCustomsDeclarationsNeedingCorrection()
    {
        var customs = new[]
        {
            new CustomsDeclarationListItem(1, "CUS-100", "SER-100", "3923", "Packaging", 1,
                "EX-100", ForeignCustomsDeclarationStatus.NeedsCorrection, "نیازمند اصلاح")
        };

        var result = ForeignTradeIntelligenceService.Analyze(
            [], customs, [], [], new DateOnly(2026, 12, 31));

        Assert.Contains(result, x => x.Severity == "critical" && x.Target == "#export-customs-history");
    }

    [Fact]
    public void Analyze_FlagsForeignCurrencyCommitmentsDueWithinFourteenDays()
    {
        var commitments = new[]
        {
            new ForeignExportExchangeCommitmentListItem(1, "FX-100", "EX-100", "USD",
                1000m, 0m, 1000m, new DateOnly(2027, 1, 10),
                ForeignExportExchangeCommitmentStatus.Active)
        };

        var result = ForeignTradeIntelligenceService.Analyze(
            [], [], [], commitments, new DateOnly(2026, 12, 31));

        Assert.Contains(result, x => x.Severity == "warning" && x.Target == "#foreign-exchange");
    }
}
