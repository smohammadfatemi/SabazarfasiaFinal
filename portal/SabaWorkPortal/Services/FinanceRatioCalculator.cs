namespace SabaWorkPortal.Services;

public sealed record FinanceRatioInputs(
    decimal CurrentAssets,
    decimal Inventory,
    decimal CashAndCashEquivalents,
    decimal CurrentLiabilities,
    decimal TotalAssets,
    decimal TotalLiabilities,
    decimal TotalEquity,
    decimal NetSales,
    decimal CostOfGoodsSold,
    decimal GrossProfit,
    decimal OperatingProfit,
    decimal NetProfit,
    decimal InterestExpense,
    decimal AverageInventory,
    decimal AverageReceivables,
    decimal NetCreditSales,
    decimal AverageFixedAssets,
    decimal AverageTotalAssets,
    decimal AverageEquity,
    decimal AveragePayables,
    decimal NetCreditPurchases,
    int PeriodDays,
    decimal? MarketCapitalization = null,
    decimal? EarningsAttributableToOwners = null,
    decimal? SalesForMarketMultiple = null,
    decimal? DividendsDeclared = null,
    decimal? NetIncomeForDividend = null);

public sealed record FinanceRatioResult(
    string Code,
    string Name,
    string Category,
    decimal? Value,
    string Unit,
    string Formula,
    string Interpretation,
    bool IsAvailable,
    string? UnavailableReason = null);

public static class FinanceRatioCalculator
{
    public static IReadOnlyList<FinanceRatioResult> Calculate(FinanceRatioInputs x)
    {
        if (x.PeriodDays <= 0) throw new ArgumentOutOfRangeException(nameof(x.PeriodDays));
        static decimal? Divide(decimal numerator, decimal denominator)
            => denominator <= 0m ? null : numerator / denominator;
        static decimal? DivideNonNegative(decimal numerator, decimal denominator)
            => numerator < 0m || denominator <= 0m ? null : numerator / denominator;
        static decimal? DividePositive(decimal numerator, decimal denominator)
            => numerator <= 0m || denominator <= 0m ? null : numerator / denominator;
        static FinanceRatioResult R(string code, string name, string category, decimal? value,
            string unit, string formula, string interpretation, string? unavailable = null)
            => new(code, name, category, value, unit, formula, interpretation, value.HasValue,
                value.HasValue ? null : unavailable ?? "مقادیر مبنا باید مثبت و قابل اتکا باشند؛ نسبت قابل محاسبه نیست.");

        var quickAssets = x.CurrentAssets - x.Inventory;
        var inventoryDays = DivideNonNegative(x.AverageInventory * x.PeriodDays, x.CostOfGoodsSold);
        var collectionDays = DivideNonNegative(x.AverageReceivables * x.PeriodDays, x.NetCreditSales);
        var paymentDays = DivideNonNegative(x.AveragePayables * x.PeriodDays, x.NetCreditPurchases);
        var operatingCycle = inventoryDays.HasValue && collectionDays.HasValue
            ? inventoryDays.Value + collectionDays.Value : (decimal?)null;
        var cashConversionCycle = operatingCycle.HasValue && paymentDays.HasValue
            ? operatingCycle.Value - paymentDays.Value : (decimal?)null;
        var creditSalesUnavailable = x.NetCreditSales > 0m
            ? "متوسط مطالبات یا فروش اعتباری خالص مثبت نیست."
            : "فروش اعتباری خالص هنوز از اسناد تفکیک و نگاشت نشده یا مقدار آن مثبت نیست.";
        var creditPurchasesUnavailable = x.NetCreditPurchases > 0m
            ? "متوسط پرداختنی یا خرید اعتباری خالص مثبت نیست."
            : "خرید اعتباری خالص هنوز از اسناد تفکیک و نگاشت نشده یا مقدار آن مثبت نیست.";
        var ratios = new List<FinanceRatioResult>
        {
            R("CURRENT", "نسبت جاری", "نقدینگی", Divide(x.CurrentAssets, x.CurrentLiabilities), "برابر",
                "دارایی جاری ÷ بدهی جاری", "توان پوشش بدهی‌های کوتاه‌مدت با دارایی‌های جاری"),
            R("QUICK", "نسبت آنی", "نقدینگی", Divide(quickAssets, x.CurrentLiabilities), "برابر",
                "(دارایی جاری − موجودی کالا) ÷ بدهی جاری", "توان پرداخت کوتاه‌مدت بدون اتکا به فروش موجودی"),
            R("CASH", "نسبت وجه نقد", "نقدینگی", Divide(x.CashAndCashEquivalents, x.CurrentLiabilities), "برابر",
                "وجه نقد و معادل نقد ÷ بدهی جاری", "پوشش فوری بدهی‌های جاری"),
            R("WORKING_CAPITAL", "سرمایه در گردش خالص", "نقدینگی", x.CurrentAssets - x.CurrentLiabilities, "ریال",
                "دارایی جاری − بدهی جاری", "مازاد منابع کوتاه‌مدت پس از کسر تعهدات کوتاه‌مدت"),
            R("INVENTORY_TURNOVER", "گردش موجودی کالا", "فعالیت", DividePositive(x.CostOfGoodsSold, x.AverageInventory), "بار در دوره",
                "بهای تمام‌شده کالای فروش‌رفته ÷ متوسط موجودی", "سرعت گردش موجودی در دوره"),
            R("DSO", "دوره وصول مطالبات", "فعالیت", collectionDays, "روز",
                "متوسط مطالبات × روزهای دوره ÷ فروش اعتباری خالص", "میانگین زمان وصول مطالبات",
                collectionDays.HasValue ? null : creditSalesUnavailable),
            R("FIXED_ASSET_TURNOVER", "گردش دارایی ثابت", "فعالیت", DividePositive(x.NetSales, x.AverageFixedAssets), "بار در دوره",
                "فروش خالص ÷ متوسط دارایی ثابت", "بهره‌وری دارایی ثابت در ایجاد فروش"),
            R("ASSET_TURNOVER", "گردش کل دارایی", "فعالیت", DividePositive(x.NetSales, x.AverageTotalAssets), "بار در دوره",
                "فروش خالص ÷ متوسط کل دارایی", "کارایی استفاده از کل دارایی‌ها"),
            R("DPO", "دوره پرداخت بدهی تجاری", "فعالیت", paymentDays, "روز",
                "متوسط پرداختنی‌ها × روزهای دوره ÷ خرید اعتباری خالص", "میانگین زمان پرداخت به تأمین‌کنندگان",
                paymentDays.HasValue ? null : creditPurchasesUnavailable),
            R("RECEIVABLE_TURNOVER", "گردش مطالبات تجاری", "فعالیت", DividePositive(x.NetCreditSales, x.AverageReceivables), "بار در دوره",
                "فروش اعتباری خالص ÷ متوسط مطالبات", "سرعت تبدیل مطالبات تجاری به وجه نقد",
                DividePositive(x.NetCreditSales, x.AverageReceivables).HasValue ? null : creditSalesUnavailable),
            R("PAYABLE_TURNOVER", "گردش پرداختنی تجاری", "فعالیت", DividePositive(x.NetCreditPurchases, x.AveragePayables), "بار در دوره",
                "خرید اعتباری خالص ÷ متوسط پرداختنی‌ها", "سرعت تسویه تعهدات تجاری با تأمین‌کنندگان",
                DividePositive(x.NetCreditPurchases, x.AveragePayables).HasValue ? null : creditPurchasesUnavailable),
            R("INVENTORY_DAYS", "دوره نگهداری موجودی کالا", "فعالیت", inventoryDays, "روز",
                "متوسط موجودی × روزهای دوره ÷ بهای تمام‌شده فروش", "میانگین مدت ماندگاری موجودی تا فروش"),
            R("OPERATING_CYCLE", "چرخه عملیاتی", "فعالیت", operatingCycle, "روز",
                "دوره نگهداری موجودی + دوره وصول مطالبات", "مدت تبدیل خرید موجودی به وصول وجه فروش"),
            R("CASH_CONVERSION_CYCLE", "چرخه تبدیل وجه نقد", "فعالیت", cashConversionCycle, "روز",
                "چرخه عملیاتی − دوره پرداخت بدهی تجاری", "مدت خالص تأمین وجه نقد موردنیاز عملیات"),
            R("DEBT_ASSETS", "نسبت بدهی به دارایی", "اهرم مالی", Divide(x.TotalLiabilities * 100m, x.TotalAssets), "%",
                "کل بدهی‌ها ÷ کل دارایی‌ها × ۱۰۰", "سهم تأمین مالی دارایی‌ها از محل بدهی"),
            R("DEBT_EQUITY", "نسبت بدهی به حقوق مالکانه", "اهرم مالی", Divide(x.TotalLiabilities, x.TotalEquity), "برابر",
                "کل بدهی‌ها ÷ حقوق مالکانه", "میزان اتکای شرکت به بدهی در برابر سرمایه"),
            R("INTEREST_COVERAGE", "پوشش هزینه بهره", "اهرم مالی", Divide(x.OperatingProfit, x.InterestExpense), "برابر",
                "سود عملیاتی ÷ هزینه بهره", "توان پوشش هزینه تأمین مالی از سود عملیاتی"),
            R("GROSS_MARGIN", "حاشیه سود ناخالص", "سودآوری", Divide(x.GrossProfit * 100m, x.NetSales), "%",
                "سود ناخالص ÷ فروش خالص × ۱۰۰", "سهم سود ناخالص از فروش"),
            R("OPERATING_MARGIN", "حاشیه سود عملیاتی", "سودآوری", Divide(x.OperatingProfit * 100m, x.NetSales), "%",
                "سود عملیاتی ÷ فروش خالص × ۱۰۰", "سودآوری عملیات اصلی"),
            R("NET_MARGIN", "حاشیه سود خالص", "سودآوری", Divide(x.NetProfit * 100m, x.NetSales), "%",
                "سود خالص ÷ فروش خالص × ۱۰۰", "سهم سود نهایی از فروش"),
            R("ROA", "بازده دارایی‌ها", "سودآوری", Divide(x.NetProfit * 100m, x.AverageTotalAssets), "%",
                "سود خالص ÷ متوسط کل دارایی × ۱۰۰", "بازده ایجادشده از دارایی‌ها"),
            R("ROE", "بازده حقوق مالکانه", "سودآوری", Divide(x.NetProfit * 100m, x.AverageEquity), "%",
                "سود خالص ÷ متوسط حقوق مالکانه × ۱۰۰", "بازده سرمایه صاحبان شرکت"),
        };

        ratios.Add(MarketRatio("PE", "نسبت قیمت به سود", DivideNullable(x.MarketCapitalization, x.EarningsAttributableToOwners),
            "برابر", "ارزش بازار ÷ سود منتسب به مالکان"));
        ratios.Add(MarketRatio("PS", "نسبت قیمت به فروش", DivideNullable(x.MarketCapitalization, x.SalesForMarketMultiple),
            "برابر", "ارزش بازار ÷ فروش"));
        ratios.Add(MarketRatio("PAYOUT", "نسبت تقسیم سود", DivideNullable(x.DividendsDeclared, x.NetIncomeForDividend) is decimal payout ? payout * 100m : null,
            "%", "سود تقسیمی ÷ سود خالص × ۱۰۰"));
        return ratios;
    }

    private static decimal? DivideNullable(decimal? numerator, decimal? denominator)
        => numerator is decimal n && denominator is decimal d && n >= 0m && d > 0m ? n / d : null;

    private static FinanceRatioResult MarketRatio(string code, string name, decimal? value, string unit, string formula)
        => new(code, name, "ارزش بازار", value, unit, formula,
            "فقط با اطلاعات معتبر بازار سرمایه قابل محاسبه است", value.HasValue,
            value.HasValue ? null : "اطلاعات ارزش بازار، سهام یا سود تقسیمی در سامانه ثبت نشده است.");
}
