using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record FinanceTrialBalanceMovement(int AccountId, decimal Debit, decimal Credit);

public sealed record FinanceTrialBalanceRow(
    int AccountId,
    string Code,
    string Name,
    FinanceAccountType AccountType,
    decimal OpeningDebitBalance,
    decimal OpeningCreditBalance,
    decimal PeriodDebit,
    decimal PeriodCredit,
    decimal DebitBalance,
    decimal CreditBalance);

public static class FinanceTrialBalanceCalculator
{
    public static IReadOnlyList<FinanceTrialBalanceRow> Calculate(
        IEnumerable<FinanceAccount> accounts,
        IEnumerable<FinanceTrialBalanceMovement> periodMovements)
        => Calculate(accounts, [], periodMovements);

    public static IReadOnlyList<FinanceTrialBalanceRow> Calculate(
        IEnumerable<FinanceAccount> accounts,
        IEnumerable<FinanceTrialBalanceMovement> openingMovements,
        IEnumerable<FinanceTrialBalanceMovement> periodMovements)
    {
        static Dictionary<int, (decimal Debit, decimal Credit)> Totals(
            IEnumerable<FinanceTrialBalanceMovement> source)
            => source.GroupBy(x => x.AccountId).ToDictionary(
                group => group.Key,
                group => (
                    Debit: group.Sum(x => x.Debit),
                    Credit: group.Sum(x => x.Credit)));

        var opening = Totals(openingMovements);
        var period = Totals(periodMovements);

        return accounts
            .Where(x => x.IsPosting && (x.IsActive || opening.ContainsKey(x.Id) || period.ContainsKey(x.Id)))
            .OrderBy(x => x.Code, StringComparer.Ordinal)
            .Select(account =>
            {
                var openingTotal = opening.GetValueOrDefault(account.Id);
                var periodTotal = period.GetValueOrDefault(account.Id);

                var openingNet = openingTotal.Debit - openingTotal.Credit;
                var closingNet = openingNet + periodTotal.Debit - periodTotal.Credit;

                return new FinanceTrialBalanceRow(
                    account.Id,
                    account.Code,
                    account.Name,
                    account.AccountType,
                    Math.Max(0m, openingNet),
                    Math.Max(0m, -openingNet),
                    periodTotal.Debit,
                    periodTotal.Credit,
                    Math.Max(0m, closingNet),
                    Math.Max(0m, -closingNet));
            })
            .ToArray();
    }
}
