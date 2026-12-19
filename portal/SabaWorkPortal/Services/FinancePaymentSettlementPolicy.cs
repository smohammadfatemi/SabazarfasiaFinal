using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class FinancePaymentSettlementPolicy
{
    public static bool MatchesCashMovement(
        FinanceJournalLine line,
        string currencyCode,
        decimal amount,
        bool isReceipt)
    {
        if (amount <= 0m || !string.Equals(line.CurrencyCode, currencyCode, StringComparison.OrdinalIgnoreCase))
            return false;

        var debit = currencyCode == "IRR" ? line.Debit : line.ForeignDebit;
        var credit = currencyCode == "IRR" ? line.Credit : line.ForeignCredit;

        return isReceipt
            ? debit == amount && credit == 0m
            : credit == amount && debit == 0m;
    }
}
