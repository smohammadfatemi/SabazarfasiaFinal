using Xunit;

public sealed class LoanAmortizationTests
{
    [Fact]
    public void Equal_Principal_Produces_Constant_Principal_And_Zero_Closing_Balance()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1200m, 0.01m, 3, 1, 0, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.PayInterest));
        Assert.Equal(new[] { 400m, 400m, 400m }, result.Rows.Select(x => x.PrincipalPaid));
        Assert.Equal(0m, result.ClosingBalance);
        Assert.Equal(24m, result.TotalInterestAccrued);
        Assert.Equal(1224m, result.TotalPayments);
        Assert.Equal(1200m, result.Rows[0].Drawdown);
    }

    [Fact]
    public void Annuity_Handles_Zero_Rate_Without_Division_By_Zero()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 0m, 4, 1, 0, LoanRepaymentMethod.Annuity, GraceInterestMode.PayInterest));
        Assert.Equal(new[] { 250m, 250m, 250m, 250m }, result.Rows.Select(x => x.PrincipalPaid));
        Assert.Equal(0m, result.TotalInterestAccrued);
        Assert.Equal(0m, result.ClosingBalance);
    }

    [Fact]
    public void Interest_Only_Grace_Period_Pays_Interest_And_Does_Not_Repay_Principal()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 0.02m, 3, 1, 1, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.PayInterest));
        Assert.Equal(20m, result.Rows[0].InterestPaid);
        Assert.Equal(0m, result.Rows[0].PrincipalPaid);
        Assert.Equal(1000m, result.Rows[0].ClosingBalance);
        Assert.Equal(0m, result.ClosingBalance);
    }

    [Fact]
    public void Capitalized_Grace_Interest_Increases_Balance_And_Is_Repaid()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 0.1m, 3, 1, 1, LoanRepaymentMethod.Bullet, GraceInterestMode.Capitalize));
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
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 0.01m, 12, 1, 0, LoanRepaymentMethod.Annuity, GraceInterestMode.PayInterest));
        Assert.Equal(0m, result.ClosingBalance);
        Assert.Equal(1000m, result.TotalPrincipalPaid);
        Assert.True(result.TotalInterestPaid > 0m);
        Assert.All(result.Rows, row => Assert.Equal(row.InterestPaid + row.PrincipalPaid, row.TotalPayment));
    }

    [Fact]
    public void Delayed_Disbursement_Does_Not_Accrue_Interest_Before_Drawdown()
    {
        var result = LoanAmortizationCalculator.Calculate(new(900m, 0.01m, 4, 3, 0, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.PayInterest));
        Assert.Equal(0m, result.Rows[0].ClosingBalance);
        Assert.Equal(0m, result.Rows[1].InterestAccrued);
        Assert.Equal(900m, result.Rows[2].Drawdown);
        Assert.Equal(9m, result.Rows[2].InterestAccrued);
        Assert.Equal(0m, result.ClosingBalance);
    }

    [Theory]
    [InlineData(0, 1, 0, 1)]
    [InlineData(100, 1, 1, 1)]
    [InlineData(100, 0, 0, 0)]
    [InlineData(100, 3, 0, 2)]
    public void Rejects_Invalid_Principal_Tenor_Disbursement_Or_Grace(decimal principal, int disbursement, int grace, int periods)
    {
        Assert.ThrowsAny<ArgumentOutOfRangeException>(() => LoanAmortizationCalculator.Calculate(
            new(principal, 0.01m, periods, disbursement, grace, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.PayInterest)));
    }

    [Fact]
    public void Request_Accepts_Explicit_String_Method_And_Grace_Values()
    {
        var request = System.Text.Json.JsonSerializer.Deserialize<LoanScheduleRequest>("""{"principal":1000,"ratePerPeriod":0.01,"totalPeriods":3,"disbursementPeriod":1,"gracePeriods":0,"repaymentMethod":"Annuity","graceInterestMode":"PayInterest","roundingDigits":4}""", new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.NotNull(request);
        Assert.Equal(LoanRepaymentMethod.Annuity, request.RepaymentMethod);
        Assert.Equal(GraceInterestMode.PayInterest, request.GraceInterestMode);
        Assert.Equal(0m, LoanAmortizationCalculator.Calculate(request).ClosingBalance);
    }

    [Fact]
    public void Every_Schedule_Row_Reconciles_Opening_And_Closing_Balances()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1234.5678m, 0.013m, 11, 1, 2, LoanRepaymentMethod.EqualPrincipal, GraceInterestMode.Capitalize));
        Assert.Equal(0m, result.ClosingBalance);
        Assert.Equal(result.OriginalPrincipal + result.Rows.Sum(x => x.CapitalizedInterest), result.TotalPrincipalPaid);
        foreach (var row in result.Rows)
            Assert.Equal(row.OpeningBalance + row.Drawdown + row.CapitalizedInterest - row.PrincipalPaid, row.ClosingBalance);
    }
    [Fact]
    public void Annuity_Remains_Numerically_Stable_For_Long_High_Rate_Tenors()
    {
        var result = LoanAmortizationCalculator.Calculate(new(1000m, 10m, 120, 1, 0, LoanRepaymentMethod.Annuity, GraceInterestMode.PayInterest));
        Assert.Equal(0m, result.ClosingBalance);
        Assert.Equal(1000m, result.TotalPrincipalPaid);
        Assert.Equal(120, result.Rows.Count);
    }
}
