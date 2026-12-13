using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record FinanceTrialBalanceMovement(int AccountId, decimal Debit, decimal Credit);
public sealed record FinanceTrialBalanceRow(
    int AccountId, string Code, string Name, FinanceAccountType AccountType,
    decimal PeriodDebit, decimal PeriodCredit, decimal DebitBalance, decimal CreditBalance);

public static class FinanceTrialBalanceCalculator
{
    public static IReadOnlyList<FinanceTrialBalanceRow> Calculate(
        IEnumerable<FinanceAccount> accounts,
        IEnumerable<FinanceTrialBalanceMovement> movements)
    {
        var totals = movements.GroupBy(x => x.AccountId).ToDictionary(
            x => x.Key,
            x => (Debit: x.Sum(v => v.Debit), Credit: x.Sum(v => v.Credit)));

        return accounts
            .Where(x => x.IsActive && x.IsPosting)
            .OrderBy(x => x.Code, StringComparer.Ordinal)
            .Select(account =>
            {
                var total = totals.GetValueOrDefault(account.Id);
                var net = total.Debit - total.Credit;
                return new FinanceTrialBalanceRow(
                    account.Id, account.Code, account.Name, account.AccountType,
                    total.Debit, total.Credit,
                    net > 0m ? net : 0m,
                    net < 0m ? -net : 0m);
            })
            .ToArray();
    }
}