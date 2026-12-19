using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record CashFlowLedgerLine(
    long JournalId,
    int AccountId,
    decimal Debit,
    decimal Credit,
    bool IsDebitNature,
    bool IsCashAccount,
    FinanceAnalysisRole? ClassificationRole,
    decimal? AbsoluteMovement = null);

public sealed record CashFlowStatementResult(
    decimal OperatingCashFlow,
    decimal InvestingCashFlow,
    decimal FinancingCashFlow,
    decimal CapitalExpenditures,
    decimal UnclassifiedCashFlow,
    decimal NetChangeInCash,
    int CashMovementJournalCount,
    int UnclassifiedJournalCount);

public static class CashFlowStatementCalculator
{
    public static CashFlowStatementResult Calculate(IEnumerable<CashFlowLedgerLine> source)
    {
        decimal operating = 0m, investing = 0m, financing = 0m, capex = 0m, unclassified = 0m, netChange = 0m;
        var cashJournalCount = 0;
        var unclassifiedJournalCount = 0;

        foreach (var journal in source.GroupBy(x => x.JournalId))
        {
            var cashLines = journal.Where(x => x.IsCashAccount).ToArray();
            var cashDelta = cashLines.Sum(x => x.IsDebitNature ? x.Debit - x.Credit : x.Credit - x.Debit);
            if (cashLines.Length == 0 || cashDelta == 0m) continue;

            cashJournalCount++;
            netChange += cashDelta;
            var counterparties = journal.Where(x => !x.IsCashAccount).ToArray();
            var weights = counterparties.Select(x => new
            {
                x.ClassificationRole,
                Weight = x.AbsoluteMovement ?? Math.Abs(x.Debit - x.Credit)
            }).Where(x => x.Weight > 0m).ToArray();
            var totalWeight = weights.Sum(x => x.Weight);
            if (totalWeight <= 0m)
            {
                unclassified += cashDelta;
                unclassifiedJournalCount++;
                continue;
            }

            var journalUnclassified = 0m;
            foreach (var item in weights)
            {
                var allocated = cashDelta * item.Weight / totalWeight;
                switch (item.ClassificationRole)
                {
                    case FinanceAnalysisRole.CashFlowOperating:
                        operating += allocated;
                        break;
                    case FinanceAnalysisRole.CashFlowInvesting:
                        investing += allocated;
                        break;
                    case FinanceAnalysisRole.CapitalExpenditure:
                        investing += allocated;
                        if (allocated < 0m) capex += -allocated;
                        break;
                    case FinanceAnalysisRole.CashFlowFinancing:
                        financing += allocated;
                        break;
                    default:
                        unclassified += allocated;
                        journalUnclassified += allocated;
                        break;
                }
            }

            if (journalUnclassified != 0m) unclassifiedJournalCount++;
        }

        return new CashFlowStatementResult(
            operating, investing, financing, capex, unclassified, netChange,
            cashJournalCount, unclassifiedJournalCount);
    }
}
