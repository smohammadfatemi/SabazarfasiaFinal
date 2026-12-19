using System.Text.Json.Serialization;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LoanRepaymentMethod { EqualPrincipal, Annuity, Bullet }
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GraceInterestMode { PayInterest, Capitalize }

public sealed record LoanScheduleRequest(
    decimal Principal,
    decimal RatePerPeriod,
    int TotalPeriods,
    int GracePeriods,
    LoanRepaymentMethod RepaymentMethod,
    GraceInterestMode GraceInterestMode,
    int RoundingDigits = 4);

public sealed record LoanScheduleRow(
    int PeriodNumber,
    decimal OpeningBalance,
    decimal InterestAccrued,
    decimal InterestPaid,
    decimal PrincipalPaid,
    decimal TotalPayment,
    decimal CapitalizedInterest,
    decimal ClosingBalance);

public sealed record LoanScheduleResult(
    decimal OriginalPrincipal,
    decimal TotalInterestAccrued,
    decimal TotalInterestPaid,
    decimal TotalPrincipalPaid,
    decimal TotalPayments,
    decimal ClosingBalance,
    IReadOnlyList<LoanScheduleRow> Rows);

public static class LoanAmortizationCalculator
{
    public static LoanScheduleResult Calculate(LoanScheduleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Principal <= 0m) throw new ArgumentOutOfRangeException(nameof(request.Principal), "Principal must be greater than zero.");
        if (request.RatePerPeriod < 0m || request.RatePerPeriod > 10m) throw new ArgumentOutOfRangeException(nameof(request.RatePerPeriod), "Periodic rate must be between zero and ten (1000%).");
        if (request.TotalPeriods is < 1 or > 120) throw new ArgumentOutOfRangeException(nameof(request.TotalPeriods), "Total periods must be between 1 and 120.");
        if (request.GracePeriods < 0 || request.GracePeriods >= request.TotalPeriods) throw new ArgumentOutOfRangeException(nameof(request.GracePeriods), "Grace periods must be non-negative and shorter than the loan tenor.");
        if (request.RoundingDigits is < 0 or > 8) throw new ArgumentOutOfRangeException(nameof(request.RoundingDigits));
        if (!Enum.IsDefined(request.RepaymentMethod)) throw new ArgumentOutOfRangeException(nameof(request.RepaymentMethod));
        if (!Enum.IsDefined(request.GraceInterestMode)) throw new ArgumentOutOfRangeException(nameof(request.GraceInterestMode));

        var digits = request.RoundingDigits;
        decimal Round(decimal value) => decimal.Round(value, digits, MidpointRounding.AwayFromZero);
        var balance = Round(request.Principal);
        var totalInterest = 0m;
        var totalInterestPaid = 0m;
        var totalPrincipalPaid = 0m;
        var totalPayments = 0m;
        var rows = new List<LoanScheduleRow>(request.TotalPeriods);

        for (var period = 1; period <= request.TotalPeriods; period++)
        {
            var opening = balance;
            var interest = Round(opening * request.RatePerPeriod);
            totalInterest += interest;
            var capitalized = period <= request.GracePeriods && request.GraceInterestMode == GraceInterestMode.Capitalize ? interest : 0m;
            var interestPaid = period <= request.GracePeriods && request.GraceInterestMode == GraceInterestMode.PayInterest ? interest : 0m;
            var principalPaid = 0m;

            if (period > request.GracePeriods)
            {
                var remainingPayments = request.TotalPeriods - period + 1;
                var principalAvailable = balance;
                principalPaid = request.RepaymentMethod switch
                {
                    LoanRepaymentMethod.EqualPrincipal => period == request.TotalPeriods ? principalAvailable : Round(principalAvailable / remainingPayments),
                    LoanRepaymentMethod.Annuity => period == request.TotalPeriods ? principalAvailable : Round(AnnuityPrincipal(principalAvailable, request.RatePerPeriod, remainingPayments, interest)),
                    LoanRepaymentMethod.Bullet => period == request.TotalPeriods ? principalAvailable : 0m,
                    _ => throw new ArgumentOutOfRangeException(nameof(request.RepaymentMethod))
                };
                principalPaid = Math.Clamp(principalPaid, 0m, principalAvailable);
                interestPaid = interest;
            }

            balance = Round(opening + capitalized - principalPaid);
            var payment = Round(interestPaid + principalPaid);
            totalInterestPaid += interestPaid;
            totalPrincipalPaid += principalPaid;
            totalPayments += payment;
            rows.Add(new LoanScheduleRow(period, opening, interest, interestPaid, principalPaid, payment, capitalized, balance));
        }

        return new LoanScheduleResult(Round(request.Principal), Round(totalInterest), Round(totalInterestPaid), Round(totalPrincipalPaid), Round(totalPayments), balance, rows);
    }

    private static decimal AnnuityPrincipal(decimal balance, decimal rate, int remainingPayments, decimal currentInterest)
    {
        if (rate == 0m) return balance / remainingPayments;
        var factor = (decimal)Math.Pow(1d + (double)rate, remainingPayments);
        var payment = balance * rate * factor / (factor - 1m);
        return payment - currentInterest;
    }
}
