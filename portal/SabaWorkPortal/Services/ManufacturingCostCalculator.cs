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
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(effectiveRates);
        if (string.IsNullOrWhiteSpace(operationCode))
            throw new ArgumentException("کد عملیات الزامی است.", nameof(operationCode));
        if (string.IsNullOrWhiteSpace(operationName))
            throw new ArgumentException("عنوان عملیات الزامی است.", nameof(operationName));

        if (input.LaborMinutes < 0 || input.MachineMinutes < 0 ||
            input.DowntimeMinutes < 0 || input.EnergyKwh < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "مقادیر زمان و مصرف عملیات نمی‌توانند منفی باشند.");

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
            ProductionCostCategory.Energy, "مصرف انرژی", "کیلووات‌ساعت");

        var overhead = GetOptionalRate(ManufacturingCostRateType.OverheadPercent);
        if (directBase > 0 && overhead is null)
            throw new InvalidOperationException("برای محاسبه بهای تمام‌شده، نرخ سربار معتبر برای تاریخ عملیات تعریف نشده است.");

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

        ManufacturingCostRate? GetOptionalRate(ManufacturingCostRateType type)
        {
            var matches = effectiveRates.Where(x => x.RateType == type).ToArray();
            if (matches.Length > 1)
                throw new InvalidOperationException($"برای نرخ {type} بیش از یک نرخ مؤثر انتخاب شده است؛ بازه اعتبار نرخ‌ها را اصلاح کنید.");
            return matches.SingleOrDefault();
        }

        void Add(ManufacturingCostRateType type, decimal quantity, ProductionCostCategory category,
            string label, string unit)
        {
            if (quantity == 0) return;
            var rate = GetOptionalRate(type)
                ?? throw new InvalidOperationException($"نرخ «{label}» برای تاریخ این عملیات ثبت نشده است؛ ابتدا نرخ هزینه را در تنظیمات تولید تعریف کنید.");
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
        if (
            (rate.RateType == ManufacturingCostRateType.OverheadPercent ? rate.UnitRate < 0 : rate.UnitRate <= 0) ||
            string.IsNullOrWhiteSpace(rate.CurrencyCode) ||
            rate.CurrencyCode.Trim().Length != 3 ||
            !rate.CurrencyCode.Trim().All(char.IsAsciiLetter))
            throw new InvalidOperationException($"نرخ {rate.RateType} باید مبلغ معتبر و کد ارز سه‌حرفی داشته باشد.");

        if (rate.RateType == ManufacturingCostRateType.OverheadPercent && rate.UnitRate > 1000m)
            throw new InvalidOperationException("درصد سربار نمی‌تواند بیشتر از ۱۰۰۰ درصد باشد.");
    }
}
