namespace SabaWorkPortal.Services;

public sealed record FinanceBankStatementLineInput(
    int LineNumber, decimal Debit, decimal Credit, decimal? RunningBalance);

public sealed record FinanceBankStatementValidationResult(
    decimal CalculatedClosingBalance,
    decimal DeclaredClosingBalance,
    decimal Difference,
    IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
    public bool IsBalanced => Difference == 0m;
}

public static class FinanceBankStatementValidator
{
    public static FinanceBankStatementValidationResult Validate(
        decimal openingBalance,
        decimal declaredClosingBalance,
        IEnumerable<FinanceBankStatementLineInput> sourceLines,
        decimal tolerance = 0.0001m)
    {
        ArgumentNullException.ThrowIfNull(sourceLines);
        if (tolerance < 0m) throw new ArgumentOutOfRangeException(nameof(tolerance));

        var errors = new List<string>();
        var lines = sourceLines.OrderBy(x => x.LineNumber).ToArray();
        if (lines.Length == 0) errors.Add("صورت‌حساب فاقد ردیف است.");

        var seen = new HashSet<int>();
        var running = openingBalance;
        foreach (var line in lines)
        {
            if (line.LineNumber <= 0 || !seen.Add(line.LineNumber))
                errors.Add($"شماره ردیف نامعتبر یا تکراری است: {line.LineNumber}.");
            if (line.Debit < 0m || line.Credit < 0m)
                errors.Add($"مبلغ بدهکار/بستانکار ردیف {line.LineNumber} منفی است.");
            if (line.Debit > 0m && line.Credit > 0m)
                errors.Add($"ردیف {line.LineNumber} هم‌زمان بدهکار و بستانکار است.");
            if (line.Debit == 0m && line.Credit == 0m)
                errors.Add($"ردیف {line.LineNumber} فاقد مبلغ است.");

            running += line.Credit - line.Debit;
            if (line.RunningBalance is decimal declaredRunning
                && Math.Abs(running - declaredRunning) > tolerance)
                errors.Add($"مانده جاری ردیف {line.LineNumber} با گردش تجمعی تطبیق ندارد.");
        }

        var difference = decimal.Round(running - declaredClosingBalance, 4, MidpointRounding.AwayFromZero);
        if (Math.Abs(difference) > tolerance)
            errors.Add("مانده پایانی صورت‌حساب با مانده محاسبه‌شده برابر نیست.");

        return new FinanceBankStatementValidationResult(
            decimal.Round(running, 4, MidpointRounding.AwayFromZero),
            declaredClosingBalance, difference, errors);
    }
}
