using Xunit;

public sealed class LoanAmortizationTests
{
    [Fact]
    public void Equal_Principal_Produces_Constant_Principal_And_Zero_Closing_Balance()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1200m, 0.01m, 3, 0, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.PayInterest));
        Assert.Equal(new[] { 400m, 400m, 400m }, result.Rows.Select(x => x.PrincipalPaid));
        Assert.Equal(0m, result.ClosingBalance);
        Assert.Equal(24m, result.TotalInterestAccrued);
        Assert.Equal(1224m, result.TotalPayments);
    }

    [Fact]
    public void Annuity_Handles_Zero_Rate_Without_Division_By_Zero()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 0m, 4, 0, LoanRepaymentMethod.Annuity, GraceInterestMode.PayInterest));
        Assert.Equal(new[] { 250m, 250m, 250m, 250m }, result.Rows.Select(x => x.PrincipalPaid));
        Assert.Equal(0m, result.TotalInterestAccrued);
        Assert.Equal(0m, result.ClosingBalance);
    }

    [Fact]
    public void Interest_Only_Grace_Period_Pays_Interest_And_Does_Not_Repay_Principal()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 0.02m, 3, 1, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.PayInterest));
        Assert.Equal(20m, result.Rows[0].InterestPaid);
        Assert.Equal(0m, result.Rows[0].PrincipalPaid);
        Assert.Equal(1000m, result.Rows[0].ClosingBalance);
        Assert.Equal(0m, result.ClosingBalance);
    }

    [Fact]
    public void Capitalized_Grace_Interest_Increases_Balance_And_Is_Repaid()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 0.1m, 3, 1, LoanRepaymentMethod.Bullet, GraceInterestMode.Capitalize));
        Assert.Equal(1100m, result.Rows[0].ClosingBalance);
        Assert.Equal(0m, result.Rows[0].InterestPaid);
        Assert.Equal(110m, result.Rows[1].InterestPaid);
        Assert.Equal(1100m, result.Rows[2].PrincipalPaid);
        Assert.Equal(0m, result.ClosingBalance);
        Assert.Equal(320m, result.TotalInterestAccrued);
    }

    [Fact]
    public void Annuity_Repays_Balance_And_Reports_Interest_Separately()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 0.01m, 12, 0, LoanRepaymentMethod.Annuity, GraceInterestMode.PayInterest));
        Assert.Equal(0m, result.ClosingBalance);
        Assert.Equal(1000m, result.TotalPrincipalPaid);
        Assert.True(result.TotalInterestPaid > 0m);
        Assert.All(result.Rows, row => Assert.Equal(row.InterestPaid + row.PrincipalPaid, row.TotalPayment));
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(100, 1, 1)]
    [InlineData(100, 0, 0)]
    public void Rejects_Invalid_Principal_Tenor_Or_Grace(decimal principal, int grace, int periods)
    {
        Assert.ThrowsAny<ArgumentOutOfRangeException>(() => LoanAmortizationCalculator.Calculate(
            new(principal, 0.01m, periods, grace, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.PayInterest)));
    }

    [Fact]
    public void Request_Accepts_Explicit_String_Method_And_Grace_Values()
    {
        var request = System.Text.Json.JsonSerializer.Deserialize<LoanScheduleRequest>("""{"principal":1000,"ratePerPeriod":0.01,"totalPeriods":3,"gracePeriods":0,"repaymentMethod":"Annuity","graceInterestMode":"PayInterest","roundingDigits":4}""", new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.NotNull(request);
        Assert.Equal(LoanRepaymentMethod.Annuity, request.RepaymentMethod);
        Assert.Equal(GraceInterestMode.PayInterest, request.GraceInterestMode);
        Assert.Equal(0m, LoanAmortizationCalculator.Calculate(request).ClosingBalance);
    }

    [Fact]
    public void Every_Schedule_Row_Reconciles_Opening_And_Closing_Balances()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1234.5678m, 0.013m, 11, 2, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.Capitalize));
        Assert.Equal(0m, result.ClosingBalance);
        Assert.Equal(result.OriginalPrincipal + result.Rows.Sum(x => x.CapitalizedInterest), result.TotalPrincipalPaid);
        foreach (var row in result.Rows)
            Assert.Equal(row.OpeningBalance + row.CapitalizedInterest - row.PrincipalPaid, row.ClosingBalance);
    }
}
