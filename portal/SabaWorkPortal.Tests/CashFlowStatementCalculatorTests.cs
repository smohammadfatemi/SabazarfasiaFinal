using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CashFlowStatementCalculatorTests
{
    [Fact]
    public void AllocatesCashMovementToMappedOperatingInvestingFinancingAndCapitalAccounts()
    {
        var lines = new[]
        {
            // Payroll payment: 70 operating and 30 capital expenditure paid from cash.
            new CashFlowLedgerLine(1, 1, 0m, 100m, true, true, FinanceAnalysisRole.CashEquivalent),
            new CashFlowLedgerLine(1, 2, 70m, 0m, true, false, FinanceAnalysisRole.CashFlowOperating),
            new CashFlowLedgerLine(1, 3, 30m, 0m, true, false, FinanceAnalysisRole.CapitalExpenditure),
            // New borrowing received.
            new CashFlowLedgerLine(2, 1, 200m, 0m, true, true, FinanceAnalysisRole.CashEquivalent),
            new CashFlowLedgerLine(2, 4, 0m, 200m, false, false, FinanceAnalysisRole.CashFlowFinancing),
            // An unmapped payment remains visible as unclassified.
            new CashFlowLedgerLine(3, 1, 0m, 40m, true, true, FinanceAnalysisRole.CashEquivalent),
            new CashFlowLedgerLine(3, 5, 40m, 0m, true, false, null)
        };

        var result = CashFlowStatementCalculator.Calculate(lines);

        Assert.Equal(-70m, result.OperatingCashFlow);
        Assert.Equal(-30m, result.InvestingCashFlow);
        Assert.Equal(200m, result.FinancingCashFlow);
        Assert.Equal(30m, result.CapitalExpenditures);
        Assert.Equal(-40m, result.UnclassifiedCashFlow);
        Assert.Equal(60m, result.NetChangeInCash);
        Assert.Equal(3, result.CashMovementJournalCount);
        Assert.Equal(1, result.UnclassifiedJournalCount);
    }

    [Fact]
    public void AggregatedDuplicateVoucherLinesPreserveOriginalAbsoluteMovementWeights()
    {
        var lines = new[]
        {
            new CashFlowLedgerLine(10, 1, 0m, 100m, true, true, FinanceAnalysisRole.CashEquivalent, 100m),
            // The same account has two opposing lines. SQL aggregation nets 60, but the original
            // allocation weight is |100| + |-40| = 140 and must not be reduced by netting.
            new CashFlowLedgerLine(10, 2, 100m, 0m, true, false, FinanceAnalysisRole.CashFlowOperating, 100m),
            new CashFlowLedgerLine(10, 2, 0m, 40m, true, false, FinanceAnalysisRole.CashFlowOperating, 40m),
            new CashFlowLedgerLine(10, 3, 60m, 0m, true, false, FinanceAnalysisRole.CashFlowInvesting, 60m)
        };

        var result = CashFlowStatementCalculator.Calculate(lines);

        Assert.Equal(-70m, result.OperatingCashFlow);
        Assert.Equal(-30m, result.InvestingCashFlow);
        Assert.Equal(-100m, result.NetChangeInCash);
    }
    [Fact]
    public void CashTransfersBetweenMappedCashAccountsDoNotCreateOperatingOrInvestingFlows()
    {
        var lines = new[]
        {
            new CashFlowLedgerLine(1, 1, 100m, 0m, true, true, FinanceAnalysisRole.CashEquivalent),
            new CashFlowLedgerLine(1, 2, 0m, 100m, true, true, FinanceAnalysisRole.CashEquivalent)
        };

        var result = CashFlowStatementCalculator.Calculate(lines);

        Assert.Equal(0m, result.NetChangeInCash);
        Assert.Equal(0m, result.OperatingCashFlow);
        Assert.Equal(0m, result.InvestingCashFlow);
        Assert.Equal(0m, result.FinancingCashFlow);
        Assert.Equal(0, result.CashMovementJournalCount);
    }
}
