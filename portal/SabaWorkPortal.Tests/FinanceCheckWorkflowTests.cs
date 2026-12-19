using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.Finance;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class FinanceCheckWorkflowTests
{
    [Theory]
    [InlineData(FinanceCheckType.Issued, FinanceCheckStatus.Issued, FinanceCheckStatus.Deposited, true)]
    [InlineData(FinanceCheckType.Issued, FinanceCheckStatus.Issued, FinanceCheckStatus.Collected, false)]
    [InlineData(FinanceCheckType.Issued, FinanceCheckStatus.Deposited, FinanceCheckStatus.Bounced, true)]
    [InlineData(FinanceCheckType.Issued, FinanceCheckStatus.Collected, FinanceCheckStatus.Deposited, false)]
    [InlineData(FinanceCheckType.Received, FinanceCheckStatus.Received, FinanceCheckStatus.Endorsed, true)]
    [InlineData(FinanceCheckType.Received, FinanceCheckStatus.Received, FinanceCheckStatus.Issued, false)]
    [InlineData(FinanceCheckType.Received, FinanceCheckStatus.Bounced, FinanceCheckStatus.Deposited, true)]
    [InlineData(FinanceCheckType.Received, FinanceCheckStatus.Cancelled, FinanceCheckStatus.Deposited, false)]
    public void Check_status_transitions_follow_the_check_type(
        FinanceCheckType type, FinanceCheckStatus current, FinanceCheckStatus next, bool expected)
    {
        Assert.Equal(expected, ChecksModel.CanTransition(type, current, next));
    }

    [Fact]
    public void Jalali_date_parser_accepts_persian_digits_and_formatter_emits_jalali()
    {
        const string jalali = "\u06F1\u06F4\u06F0\u06F5/\u06F0\u06F9/\u06F2\u06F8";
        Assert.True(ChecksModel.TryParseJalali(jalali, out var parsed));
        Assert.Equal(new DateOnly(2026, 12, 19), parsed);
        Assert.Equal(jalali, ChecksModel.FormatJalali(parsed));
    }

    [Theory]
    [InlineData("\u06F1\u06F4\u06F0\u06F5/\u06F1\u06F3/\u06F0\u06F1")]
    [InlineData("\u06F1\u06F4\u06F0\u06F5/\u06F0\u06F7/\u06F3\u06F1")]
    [InlineData("not-a-date")]
    public void Jalali_date_parser_rejects_invalid_dates(string value)
    {
        Assert.False(ChecksModel.TryParseJalali(value, out _));
    }
}
