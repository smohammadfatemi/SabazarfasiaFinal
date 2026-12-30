using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record InventoryValuationLayerSlice(long LayerId, decimal Quantity, decimal UnitCost, decimal ExtendedCost);

public static class InventoryValuationLayerAllocator
{
    public static IReadOnlyList<InventoryValuationLayerSlice> Allocate(
        IReadOnlyCollection<InventoryValuationLayer> source,
        decimal quantity,
        InventoryValuationMethod method)
    {
        if (quantity <= 0m || quantity != decimal.Round(quantity, 6))
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (source.Count == 0)
            throw new InvalidOperationException("برای موجودی آزاد انتخاب‌شده، لایه بهای قابل‌مصرف ثبت نشده است.");
        if (source.Any(x => x.RemainingQuantity <= 0m || x.UnitCost < 0m || string.IsNullOrWhiteSpace(x.CurrencyCode)))
            throw new InvalidOperationException("مقدار مانده، بهای واحد یا ارز در لایه‌های ارزش‌گذاری معتبر نیست.");
        var currencies = source.Select(x => x.CurrencyCode.Trim().ToUpperInvariant()).Distinct(StringComparer.Ordinal).ToArray();
        if (currencies.Length != 1)
            throw new InvalidOperationException("ارزش‌گذاری چندارزی بدون نرخ تبدیل تأییدشده امکان‌پذیر نیست.");
        if (quantity > source.Sum(x => x.RemainingQuantity))
            throw new InvalidOperationException("مانده لایه‌های ارزش‌گذاری از مقدار خروج فیزیکی درخواستی کمتر است.");

        var ordered = method == InventoryValuationMethod.LIFO
            ? source.OrderByDescending(x => x.EffectiveAtUtc).ThenByDescending(x => x.Id).ToList()
            : source.OrderBy(x => x.EffectiveAtUtc).ThenBy(x => x.Id).ToList();

        if (method is InventoryValuationMethod.ActualLotCost or InventoryValuationMethod.SpecificIdentification)
        {
            if (source.Count != 1)
                throw new InvalidOperationException("بهای واقعی بچ به یک لایه بهای فعال برای بچ انتخاب‌شده نیاز دارد؛ ابتدا سوابق لایه‌های آن را مغایرت‌گیری کنید.");
            var layer = source.Single();
            return [new InventoryValuationLayerSlice(layer.Id, quantity, layer.UnitCost,
                decimal.Round(quantity * layer.UnitCost, 2, MidpointRounding.AwayFromZero))];
        }

        if (method is InventoryValuationMethod.FIFO or InventoryValuationMethod.LIFO)
        {
            var remaining = quantity;
            var result = new List<InventoryValuationLayerSlice>();
            foreach (var layer in ordered)
            {
                var take = Math.Min(remaining, layer.RemainingQuantity);
                if (take > 0m)
                    result.Add(new InventoryValuationLayerSlice(layer.Id, take, layer.UnitCost,
                        decimal.Round(take * layer.UnitCost, 2, MidpointRounding.AwayFromZero)));
                remaining -= take;
                if (remaining == 0m) break;
            }
            if (remaining != 0m) throw new InvalidOperationException("موجودی آزاد کافی در لایه‌های ارزش‌گذاری وجود ندارد.");
            return result;
        }

        if (method == InventoryValuationMethod.MovingWeightedAverage)
            throw new InvalidOperationException("ثبت با میانگین موزون متحرک مجاز نیست؛ ابتدا دامنه مصوب میانگین‌گیری (شرکت، کالا، انبار یا محل) را تعیین و مغایرت‌گیری کنید.");

        throw new ArgumentOutOfRangeException(nameof(method), "روش ارزش‌گذاری موجودی پشتیبانی نمی‌شود.");
    }
}
