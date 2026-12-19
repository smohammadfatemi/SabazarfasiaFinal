using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinancePaymentSettlementPolicyTests
{
    [Fact]
    public void CashReceipt_RequiresExactDebit()
    {
        var line = new FinanceJournalLine { CurrencyCode = "IRR", Debit = 1250m };
        Assert.True(FinancePaymentSettlementPolicy.MatchesCashMovement(line, "IRR", 1250m, true));
        Assert.False(FinancePaymentSettlementPolicy.MatchesCashMovement(line, "IRR", 1251m, true));
    }

    [Fact]
    public void CashPayment_RequiresExactCredit()
    {
        var line = new FinanceJournalLine { CurrencyCode = "IRR", Credit = 780m };
        Assert.True(FinancePaymentSettlementPolicy.MatchesCashMovement(line, "IRR", 780m, false));
        Assert.False(FinancePaymentSettlementPolicy.MatchesCashMovement(line, "IRR", 780m, true));
    }

    [Fact]
    public void ForeignCurrency_UsesForeignDebitAndCredit()
    {
        var receipt = new FinanceJournalLine { CurrencyCode = "USD", ForeignDebit = 50m, Debit = 2100000m };
        var payment = new FinanceJournalLine { CurrencyCode = "USD", ForeignCredit = 30m, Credit = 1260000m };
        Assert.True(FinancePaymentSettlementPolicy.MatchesCashMovement(receipt, "USD", 50m, true));
        Assert.True(FinancePaymentSettlementPolicy.MatchesCashMovement(payment, "USD", 30m, false));
        Assert.False(FinancePaymentSettlementPolicy.MatchesCashMovement(receipt, "USD", 2100000m, true));
    }

    [Fact]
    public void RejectsWrongCurrencyZeroAndTwoSidedLines()
    {
        Assert.False(FinancePaymentSettlementPolicy.MatchesCashMovement(
            new FinanceJournalLine { CurrencyCode = "USD", ForeignDebit = 5m }, "IRR", 5m, true));
        Assert.False(FinancePaymentSettlementPolicy.MatchesCashMovement(
            new FinanceJournalLine { CurrencyCode = "IRR", Debit = 5m, Credit = 5m }, "IRR", 5m, true));
        Assert.False(FinancePaymentSettlementPolicy.MatchesCashMovement(
            new FinanceJournalLine { CurrencyCode = "IRR", Debit = 5m }, "IRR", 0m, true));
    }
}
