using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.ForeignTrade;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ForeignTradeIntelligenceServiceTests
{
    [Fact]
    public void Analyze_FlagsOverdueForeignCurrencyCommitmentAndNetBalance()
    {
        var commitments = new[]
        {
            new ForeignExportExchangeCommitmentListItem(
                1, "FX-001", "EX-001", "USD", 1000m, 200m, 800m,
                new DateOnly(2026, 12, 30), ForeignExportExchangeCommitmentStatus.Active)
        };

        var result = ForeignTradeIntelligenceService.Analyze(
            [], [], [], commitments, new DateOnly(2026, 12, 31));

        Assert.Contains(result, x => x.Severity == "critical" && x.Title.Contains("سررسید"));
        Assert.Contains(result, x => x.Severity == "info" && x.Metric.Contains("USD"));
    }

    [Fact]
    public void Analyze_FlagsActiveOrderWithoutCustomsDeclaration()
    {
        var orders = new[]
        {
            new ForeignExportOrderListItem(1, "EX-001", "SO-001", "UAE", "Jebel Ali", "LIC-1",
                ForeignExportOrderStatus.ReadyForShipment, "آماده ارسال")
        };

        var result = ForeignTradeIntelligenceService.Analyze(
            orders, [], [], [], new DateOnly(2026, 12, 31));

        Assert.Contains(result, x => x.Severity == "warning" && x.Title.Contains("اظهارنامه"));
    }

    [Fact]
    public void Analyze_FlagsMissingShipmentDocumentsAndTracksTransit()
    {
        var shipments = new[]
        {
            new ForeignExportShipmentListItem(1, "SHP-001", "EX-001", "CUS-001", "دریایی",
                "Carrier", "", "", "Product", 10m, "Carton", 10,
                ForeignExportShipmentStatus.InTransit, "در مسیر")
        };

        var result = ForeignTradeIntelligenceService.Analyze(
            [], [], shipments, [], new DateOnly(2026, 12, 31), new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc));

        Assert.Contains(result, x => x.Severity == "warning" && x.Title.Contains("مدارک حمل"));
        Assert.Contains(result, x => x.Severity == "info" && x.Title.Contains("محموله"));
    }

    [Fact]
    public void Analyze_FlagsShipmentPastEstimatedArrivalThatIsStillInTransit()
    {
        var shipments = new[]
        {
            new ForeignExportShipmentListItem(2, "SHP-002", "EX-002", "CUS-002", "Ø¯Ø±ÛŒØ§ÛŒÛŒ",
                "Carrier", "BL-002", "CONT-002", "Product", 10m, "Carton", 10,
                ForeignExportShipmentStatus.InTransit, "Ø¯Ø± Ù…Ø³ÛŒØ±", null,
                new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc))
        };

        var result = ForeignTradeIntelligenceService.Analyze(
            [], [], shipments, [], new DateOnly(2026, 12, 31), new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc));

        Assert.Contains(result, x => x.Severity == "critical"
            && x.Title.Contains("\u062a\u0623\u062e\u06cc\u0631"));
    }
    [Fact]
    public void Analyze_ReturnsStableStateWhenNoRulesAreTriggered()
    {
        var result = ForeignTradeIntelligenceService.Analyze([], [], [], [], new DateOnly(2026, 12, 31));

        var insight = Assert.Single(result);
        Assert.Equal("success", insight.Severity);
    }
}
