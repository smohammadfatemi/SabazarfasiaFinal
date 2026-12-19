namespace SabaWorkPortal.Services;

public sealed record SupplierPayableAgingInput(string CurrencyCode, DateTime? DueDateUtc, decimal Balance);

public sealed record SupplierPayableAgingRow(
    string CurrencyCode,
    decimal NotDue,
    decimal Days1To30,
    decimal Days31To60,
    decimal Days61To90,
    decimal Over90Days,
    decimal NoDueDate)
{
    public decimal Total => NotDue + Days1To30 + Days31To60 + Days61To90 + Over90Days + NoDueDate;
}

public static class SupplierPayablesAgingCalculator
{
    public static IReadOnlyList<SupplierPayableAgingRow> Calculate(
        IEnumerable<SupplierPayableAgingInput> entries, DateTime asOfDate)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var asOf = asOfDate.Date;
        return entries
            .Where(x => x.Balance > 0m)
            .GroupBy(x => (x.CurrencyCode ?? "").Trim().ToUpperInvariant())
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(group =>
            {
                decimal notDue = 0m, days1To30 = 0m, days31To60 = 0m, days61To90 = 0m, over90 = 0m, noDueDate = 0m;
                foreach (var entry in group)
                {
                    if (!entry.DueDateUtc.HasValue)
                    {
                        noDueDate += entry.Balance;
                        continue;
                    }

                    var daysOverdue = (asOf - entry.DueDateUtc.Value.Date).Days;
                    if (daysOverdue <= 0) notDue += entry.Balance;
                    else if (daysOverdue <= 30) days1To30 += entry.Balance;
                    else if (daysOverdue <= 60) days31To60 += entry.Balance;
                    else if (daysOverdue <= 90) days61To90 += entry.Balance;
                    else over90 += entry.Balance;
                }

                return new SupplierPayableAgingRow(group.Key, notDue, days1To30, days31To60, days61To90, over90, noDueDate);
            })
            .ToArray();
    }
}
