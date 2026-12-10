using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record ManufacturingOperationCostInput(
    decimal LaborMinutes,
    decimal MachineMinutes,
    decimal DowntimeMinutes,
    decimal EnergyKwh);

public sealed record ManufacturingOperationCostLine(
    ProductionCostCategory Category,
    decimal Quantity,
    decimal UnitRate,
    decimal Amount,
    string CurrencyCode,
    int CostRateId,
    string Description);

public static class ManufacturingCostCalculator
{
    public static IReadOnlyList<ManufacturingOperationCostLine> Calculate(
        ManufacturingOperationCostInput input,
        IReadOnlyCollection<ManufacturingCostRate> effectiveRates,
        string operationCode,
        string operationName)
    {
        if (input.LaborMinutes < 0 || input.MachineMinutes < 0 ||
            input.DowntimeMinutes < 0 || input.EnergyKwh < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Operation quantities cannot be negative.");

        var lines = new List<ManufacturingOperationCostLine>();
        var directBase = 0m;
        var currencies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        Add(ManufacturingCostRateType.DirectLaborPerMinute, input.LaborMinutes,
            ProductionCostCategory.Labor, "دستمزد مستقیم", "دقیقه");
        Add(ManufacturingCostRateType.MachinePerMinute, input.MachineMinutes,
            ProductionCostCategory.Machine, "کارکرد ماشین", "دقیقه");
        Add(ManufacturingCostRateType.DowntimePerMinute, input.DowntimeMinutes,
            ProductionCostCategory.Machine, "هزینه توقف ماشین", "دقیقه");
        Add(ManufacturingCostRateType.EnergyPerKwh, input.EnergyKwh,
            ProductionCostCategory.Energy, "مصرف انرژی", "kWh");

        var overhead = effectiveRates.SingleOrDefault(x => x.RateType == ManufacturingCostRateType.OverheadPercent);
        if (directBase > 0 && overhead is null)
            throw new InvalidOperationException("نرخ تخصیص سربار برای تاریخ عملیات ثبت نشده است؛ برای جلوگیری از کم‌نمایی بهای تمام‌شده، ابتدا نرخ سربار را تعریف کنید.");
        if (overhead is not null && directBase > 0)
        {
            ValidateRate(overhead);
            currencies.Add(overhead.CurrencyCode.Trim().ToUpperInvariant());
            var amount = decimal.Round(directBase * overhead.UnitRate / 100m, 2, MidpointRounding.AwayFromZero);
            lines.Add(new ManufacturingOperationCostLine(
                ProductionCostCategory.Overhead, directBase, overhead.UnitRate, amount,
                overhead.CurrencyCode.Trim().ToUpperInvariant(), overhead.Id,
                $"سربار {overhead.UnitRate:N4}% بر مبنای هزینه مستقیم عملیات {operationCode}"));
        }

        if (currencies.Count > 1)
            throw new InvalidOperationException("نرخ‌های دستمزد، ماشین، انرژی و سربار باید ارز یکسان داشته باشند.");

        return lines;

        void Add(ManufacturingCostRateType type, decimal quantity, ProductionCostCategory category,
            string label, string unit)
        {
            if (quantity == 0) return;
            var rate = effectiveRates.SingleOrDefault(x => x.RateType == type)
                ?? throw new InvalidOperationException($"نرخ «{label}» برای این تاریخ ثبت نشده است؛ ابتدا نرخ هزینه را در تنظیمات تولید تعریف کنید.");
            ValidateRate(rate);
            var currency = rate.CurrencyCode.Trim().ToUpperInvariant();
            currencies.Add(currency);
            var amount = decimal.Round(quantity * rate.UnitRate, 2, MidpointRounding.AwayFromZero);
            directBase += amount;
            lines.Add(new ManufacturingOperationCostLine(
                category, quantity, rate.UnitRate, amount, currency, rate.Id,
                $"{label} عملیات {operationCode} - {operationName} ({quantity:N3} {unit} × {rate.UnitRate:N6})"));
        }
    }

    private static void ValidateRate(ManufacturingCostRate rate)
    {
        if ((rate.RateType == ManufacturingCostRateType.OverheadPercent ? rate.UnitRate < 0 : rate.UnitRate <= 0) ||
            rate.CurrencyCode.Length != 3 || !rate.CurrencyCode.All(char.IsAsciiLetter))
            throw new InvalidOperationException($"نرخ {rate.RateType} باید مبلغ مثبت و کد ارز سه‌حرفی معتبر داشته باشد.");
        if (rate.RateType == ManufacturingCostRateType.OverheadPercent && rate.UnitRate > 1000m)
            throw new InvalidOperationException("درصد سربار نمی‌تواند از ۱۰۰۰ درصد بیشتر باشد.");
    }
}
