using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record FinanceStatementAccountRow(
    int AccountId,
    string Code,
    string Name,
    FinanceAccountType AccountType,
    decimal DebitBalance,
    decimal CreditBalance,
    decimal Amount);

public sealed record FinanceStatementResult(
    IReadOnlyList<FinanceStatementAccountRow> BalanceSheetRows,
    IReadOnlyList<FinanceStatementAccountRow> IncomeRows,
    decimal TotalAssets,
    decimal TotalLiabilities,
    decimal TotalEquity,
    decimal TotalRevenue,
    decimal TotalExpenses,
    decimal TotalCostOfSales,
    decimal NetProfit,
    decimal CumulativeNetIncome,
    decimal BalanceSheetDifference);

public static class FinanceStatementCalculator
{
    public static FinanceStatementResult Calculate(
        IEnumerable<FinanceAccount> accounts,
        IEnumerable<FinanceTrialBalanceMovement> cumulativeMovements,
        IEnumerable<FinanceTrialBalanceMovement> periodMovements)
    {
        static Dictionary<int, (decimal Debit, decimal Credit)> Aggregate(
            IEnumerable<FinanceTrialBalanceMovement> movements)
            => movements.GroupBy(x => x.AccountId).ToDictionary(
                g => g.Key,
                g => (g.Sum(x => x.Debit), g.Sum(x => x.Credit)));

        var cumulative = Aggregate(cumulativeMovements);
        var period = Aggregate(periodMovements);
        var postingAccounts = accounts.Where(x => x.IsPosting).OrderBy(x => x.Code).ToArray();

        var balanceRows = new List<FinanceStatementAccountRow>();
        var incomeRows = new List<FinanceStatementAccountRow>();

        foreach (var account in postingAccounts)
        {
            var cumulativeTotal = cumulative.GetValueOrDefault(account.Id);
            var cumulativeNet = cumulativeTotal.Debit - cumulativeTotal.Credit;
            var periodTotal = period.GetValueOrDefault(account.Id);
            var periodNet = periodTotal.Debit - periodTotal.Credit;

            if (account.AccountType is FinanceAccountType.Asset or FinanceAccountType.Liability)
            {
                var naturalBalance = account.Nature == FinanceAccountNature.Debit ? cumulativeNet : -cumulativeNet;
                var presentationType = naturalBalance >= 0m
                    ? account.AccountType
                    : account.AccountType == FinanceAccountType.Asset
                        ? FinanceAccountType.Liability
                        : FinanceAccountType.Asset;
                balanceRows.Add(new FinanceStatementAccountRow(
                    account.Id,
                    account.Code,
                    account.Name,
                    presentationType,
                    Math.Max(0m, cumulativeNet),
                    Math.Max(0m, -cumulativeNet),
                    Math.Abs(naturalBalance)));
            }
            else if (account.AccountType == FinanceAccountType.Equity)
            {
                var equityBalance = account.Nature == FinanceAccountNature.Debit ? cumulativeNet : -cumulativeNet;
                balanceRows.Add(new FinanceStatementAccountRow(
                    account.Id, account.Code, account.Name, FinanceAccountType.Equity,
                    Math.Max(0m, cumulativeNet), Math.Max(0m, -cumulativeNet), equityBalance));
            }
            else if (account.AccountType is FinanceAccountType.Revenue or FinanceAccountType.Expense or FinanceAccountType.CostOfSales)
            {
                var amount = account.AccountType == FinanceAccountType.Revenue ? -periodNet : periodNet;
                incomeRows.Add(new FinanceStatementAccountRow(
                    account.Id, account.Code, account.Name, account.AccountType,
                    periodTotal.Debit, periodTotal.Credit, amount));
            }
        }

        var totalAssets = balanceRows.Where(x => x.AccountType == FinanceAccountType.Asset).Sum(x => x.Amount);
        var totalLiabilities = balanceRows.Where(x => x.AccountType == FinanceAccountType.Liability).Sum(x => x.Amount);
        var totalEquity = balanceRows.Where(x => x.AccountType == FinanceAccountType.Equity).Sum(x => x.Amount);
        var totalRevenue = incomeRows.Where(x => x.AccountType == FinanceAccountType.Revenue).Sum(x => x.Amount);
        var totalExpenses = incomeRows.Where(x => x.AccountType == FinanceAccountType.Expense).Sum(x => x.Amount);
        var totalCostOfSales = incomeRows.Where(x => x.AccountType == FinanceAccountType.CostOfSales).Sum(x => x.Amount);
        var netProfit = totalRevenue - totalExpenses - totalCostOfSales;

        var cumulativeNetIncome = postingAccounts
            .Where(x => x.AccountType is FinanceAccountType.Revenue or FinanceAccountType.Expense or FinanceAccountType.CostOfSales)
            .Sum(account =>
            {
                var total = cumulative.GetValueOrDefault(account.Id);
                var net = total.Debit - total.Credit;
                return -net;
            });

        return new FinanceStatementResult(
            balanceRows.Where(x => x.DebitBalance != 0m || x.CreditBalance != 0m).ToArray(),
            incomeRows.Where(x => x.Amount != 0m).ToArray(),
            totalAssets, totalLiabilities, totalEquity,
            totalRevenue, totalExpenses, totalCostOfSales,
            netProfit, cumulativeNetIncome,
            totalAssets - totalLiabilities - totalEquity - cumulativeNetIncome);
    }
}
