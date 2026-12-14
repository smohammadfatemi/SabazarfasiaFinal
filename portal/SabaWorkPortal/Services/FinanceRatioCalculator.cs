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
    decimal? NetIncomeForDividend = null,
    decimal? AverageWorkingCapital = null,
    decimal? OperatingExpenses = null,
    decimal? RetainedEarnings = null,
    decimal? DepreciationAndAmortization = null,
    decimal? TaxExpense = null,
    decimal? InterestBearingDebt = null,
    decimal? OperatingCashFlow = null,
    decimal? CapitalExpenditures = null,
    decimal? ProfitBeforeTax = null,
    decimal? PreviousPeriodSales = null,
    decimal? PreviousPeriodNetProfit = null,
    decimal? PreviousPeriodTotalAssets = null,
    decimal? Wacc = null,
    decimal? Nopat = null,
    decimal? InvestedCapital = null);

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
        var workingCapital = x.CurrentAssets - x.CurrentLiabilities;
        var longTermLiabilities = x.TotalLiabilities - x.CurrentLiabilities;
        var equityMultiplier = DividePositive(x.AverageTotalAssets, x.AverageEquity);
        var netMargin = Divide(x.NetProfit, x.NetSales);
        var assetTurnover = DividePositive(x.NetSales, x.AverageTotalAssets);
        var dupontThree = netMargin.HasValue && assetTurnover.HasValue && equityMultiplier.HasValue
            ? netMargin.Value * assetTurnover.Value * equityMultiplier.Value * 100m : (decimal?)null;
        var profitBeforeTax = x.ProfitBeforeTax ?? (x.TaxExpense is decimal tax ? x.NetProfit + tax : (decimal?)null);
        var taxBurden = profitBeforeTax is decimal pbt && pbt > 0m ? Divide(x.NetProfit, pbt) : null;
        var interestBurden = profitBeforeTax is decimal pbt2 ? Divide(pbt2, x.OperatingProfit) : null;
        var dupontFive = taxBurden.HasValue && interestBurden.HasValue && netMargin.HasValue
            && assetTurnover.HasValue && equityMultiplier.HasValue
            ? taxBurden.Value * interestBurden.Value * (x.OperatingProfit / x.NetSales)
                * assetTurnover.Value * equityMultiplier.Value * 100m : (decimal?)null;
        var ebitda = x.DepreciationAndAmortization is decimal depreciation
            ? x.OperatingProfit + depreciation : (decimal?)null;
        var taxRate = x.TaxExpense is decimal taxAmount && profitBeforeTax is decimal pretax && pretax > 0m
            ? Divide(taxAmount, pretax) : null;
        var nopat = x.Nopat ?? (taxRate.HasValue ? x.OperatingProfit * (1m - taxRate.Value) : (decimal?)null);
        var investedCapital = x.InvestedCapital ?? (x.InterestBearingDebt is decimal debt
            ? debt + x.TotalEquity - x.CashAndCashEquivalents : (decimal?)null);
        var freeCashFlow = x.OperatingCashFlow is decimal cfo && x.CapitalExpenditures is decimal capex
            ? cfo - capex : (decimal?)null;
        var payoutRatio = DivideNullable(x.DividendsDeclared, x.NetIncomeForDividend) is decimal payout
            ? payout * 100m : (decimal?)null;
        static decimal? Growth(decimal current, decimal? previous)
            => previous is decimal prior && prior > 0m ? (current - prior) / prior * 100m : null;
        decimal? altmanZPrime = null;
        if (x.RetainedEarnings is decimal retained && x.TotalAssets > 0m && x.TotalLiabilities > 0m)
        {
            var wcToAssets = Divide(workingCapital, x.TotalAssets);
            var retainedToAssets = Divide(retained, x.TotalAssets);
            var ebitToAssets = Divide(x.OperatingProfit, x.TotalAssets);
            var equityToLiabilities = Divide(x.TotalEquity, x.TotalLiabilities);
            var salesToAssets = Divide(x.NetSales, x.TotalAssets);
            if (wcToAssets.HasValue && retainedToAssets.HasValue && ebitToAssets.HasValue
                && equityToLiabilities.HasValue && salesToAssets.HasValue)
                altmanZPrime = 0.717m * wcToAssets.Value + 0.847m * retainedToAssets.Value
                    + 3.107m * ebitToAssets.Value + 0.420m * equityToLiabilities.Value
                    + 0.998m * salesToAssets.Value;
        }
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

        ratios.Add(R("EQUITY_RATIO", "نسبت حقوق مالکانه به دارایی", "ساختار سرمایه", Divide(x.TotalEquity * 100m, x.TotalAssets), "%",
            "حقوق مالکانه ÷ کل دارایی‌ها × ۱۰۰", "سهم منابع متعلق به مالکان از کل دارایی‌ها", "کل دارایی یا حقوق مالکانه مثبت نیست."));
        ratios.Add(R("DEBT_TO_CAPITAL", "نسبت بدهی به سرمایه", "ساختار سرمایه", Divide(x.TotalLiabilities * 100m, x.TotalLiabilities + x.TotalEquity), "%",
            "کل بدهی‌ها ÷ (کل بدهی‌ها + حقوق مالکانه) × ۱۰۰", "سهم بدهی در ساختار سرمایه", "مجموع بدهی و حقوق مالکانه مثبت نیست."));
        ratios.Add(R("EQUITY_MULTIPLIER", "ضریب فزاینده حقوق مالکانه", "ساختار سرمایه", equityMultiplier, "برابر",
            "متوسط کل دارایی ÷ متوسط حقوق مالکانه", "شدت استفاده از اهرم مالی در ایجاد دارایی"));
        ratios.Add(R("WORKING_CAPITAL_TO_ASSETS", "سرمایه در گردش به دارایی", "نقدینگی", Divide(workingCapital * 100m, x.TotalAssets), "%",
            "سرمایه در گردش خالص ÷ کل دارایی‌ها × ۱۰۰", "سهم سرمایه در گردش در ساختار دارایی"));
        ratios.Add(R("CURRENT_ASSET_SHARE", "سهم دارایی جاری", "نقدینگی", Divide(x.CurrentAssets * 100m, x.TotalAssets), "%",
            "دارایی جاری ÷ کل دارایی‌ها × ۱۰۰", "ترکیب دارایی‌ها و میزان نقدشوندگی ساختار دارایی"));
        ratios.Add(R("CURRENT_LIABILITIES_SHARE", "سهم بدهی جاری از کل بدهی", "ساختار سرمایه", Divide(x.CurrentLiabilities * 100m, x.TotalLiabilities), "%",
            "بدهی جاری ÷ کل بدهی‌ها × ۱۰۰", "تمرکز سررسید تعهدات در کوتاه‌مدت"));
        ratios.Add(R("LONG_TERM_LIABILITIES_TO_ASSETS", "بدهی غیرجاری به دارایی", "ساختار سرمایه", Divide(longTermLiabilities * 100m, x.TotalAssets), "%",
            "(کل بدهی − بدهی جاری) ÷ کل دارایی × ۱۰۰", "وزن تعهدات غیرجاری در ساختار دارایی"));
        ratios.Add(R("CASH_TO_ASSETS", "وجه نقد به کل دارایی", "نقدینگی", Divide(x.CashAndCashEquivalents * 100m, x.TotalAssets), "%",
            "وجه نقد و معادل نقد ÷ کل دارایی × ۱۰۰", "سهم نقدشوندگی فوری از کل دارایی"));
        ratios.Add(R("CASH_TO_CURRENT_ASSETS", "وجه نقد به دارایی جاری", "نقدینگی", Divide(x.CashAndCashEquivalents * 100m, x.CurrentAssets), "%",
            "وجه نقد و معادل نقد ÷ دارایی جاری × ۱۰۰", "ترکیب نقدی دارایی‌های جاری"));
        ratios.Add(R("INVENTORY_TO_CURRENT_ASSETS", "موجودی به دارایی جاری", "نقدینگی", Divide(x.Inventory * 100m, x.CurrentAssets), "%",
            "موجودی کالا ÷ دارایی جاری × ۱۰۰", "میزان تمرکز دارایی جاری در موجودی کالا"));
        ratios.Add(R("WORKING_CAPITAL_TURNOVER", "گردش سرمایه در گردش", "فعالیت", DividePositive(x.NetSales, x.AverageWorkingCapital ?? 0m), "بار در دوره",
            "فروش خالص ÷ متوسط سرمایه در گردش", "کارایی سرمایه در گردش در ایجاد فروش",
            x.AverageWorkingCapital.HasValue ? null : "مانده افتتاحیه و اختتامیه سرمایه در گردش برای دوره انتخابی آماده نیست."));
        ratios.Add(R("ASSET_INTENSITY", "شدت سرمایه‌گذاری دارایی", "فعالیت", DividePositive(x.AverageTotalAssets, x.NetSales), "برابر",
            "متوسط کل دارایی ÷ فروش خالص", "میزان دارایی موردنیاز برای ایجاد یک واحد فروش"));
        ratios.Add(R("COGS_TO_SALES", "نسبت بهای تمام‌شده به فروش", "سودآوری", Divide(x.CostOfGoodsSold * 100m, x.NetSales), "%",
            "بهای تمام‌شده فروش ÷ فروش خالص × ۱۰۰", "سهم هزینه مستقیم محصول از فروش"));
        ratios.Add(R("OPERATING_EXPENSE_RATIO", "نسبت هزینه عملیاتی به فروش", "سودآوری", x.OperatingExpenses is decimal opEx ? Divide(opEx * 100m, x.NetSales) : null, "%",
            "هزینه عملیاتی ÷ فروش خالص × ۱۰۰", "وزن هزینه‌های عملیاتی در فروش",
            x.OperatingExpenses.HasValue ? null : "نگاشت هزینه‌های عملیاتی برای دوره انتخابی کامل نیست."));
        ratios.Add(R("ROCE", "بازده سرمایه به‌کارگرفته‌شده", "سودآوری", Divide(x.OperatingProfit * 100m, x.TotalAssets - x.CurrentLiabilities), "%",
            "سود عملیاتی ÷ (کل دارایی − بدهی جاری) × ۱۰۰", "بازده منابع بلندمدت به‌کارگرفته‌شده در عملیات"));
        ratios.Add(R("DUPONT_3_FACTOR", "بازده حقوق مالکانه به روش DuPont سه‌جزئی", "تحلیل DuPont", dupontThree, "%",
            "حاشیه سود خالص × گردش دارایی × ضریب فزاینده حقوق مالکانه", "تفکیک ROE به سودآوری، کارایی دارایی و اهرم"));
        ratios.Add(R("TAX_BURDEN", "بار مالیاتی", "تحلیل DuPont", taxBurden is decimal tb ? tb * 100m : null, "%",
            "سود خالص ÷ سود قبل از مالیات × ۱۰۰", "اثر مالیات بر تبدیل سود قبل از مالیات به سود خالص",
            profitBeforeTax.HasValue ? null : "سود قبل از مالیات یا نگاشت هزینه مالیات در دسترس نیست."));
        ratios.Add(R("INTEREST_BURDEN", "بار هزینه تأمین مالی", "تحلیل DuPont", interestBurden is decimal ib ? ib * 100m : null, "%",
            "سود قبل از مالیات ÷ سود عملیاتی × ۱۰۰", "اثر هزینه‌های تأمین مالی و اقلام غیرعملیاتی بر سود",
            profitBeforeTax.HasValue ? null : "سود قبل از مالیات هنوز از سرفصل‌های مالی تفکیک نشده است."));
        ratios.Add(R("DUPONT_5_FACTOR", "DuPont پنج‌جزئی", "تحلیل DuPont", dupontFive, "%",
            "بار مالیاتی × بار بهره × حاشیه EBIT × گردش دارایی × ضریب حقوق مالکانه",
            "تفکیک بازده حقوق مالکانه به مالیات، تأمین مالی، عملیات، کارایی و اهرم",
            dupontFive.HasValue ? null : "برای مدل پنج‌جزئی، سود قبل از مالیات و سرفصل مالیات باید قابل اتکا باشد."));
        ratios.Add(R("EBITDA_MARGIN", "حاشیه EBITDA", "سودآوری", ebitda.HasValue ? Divide(ebitda.Value * 100m, x.NetSales) : null, "%",
            "(سود عملیاتی + استهلاک) ÷ فروش خالص × ۱۰۰", "سودآوری عملیاتی پیش از بهره، مالیات و استهلاک",
            ebitda.HasValue ? null : "نگاشت هزینه استهلاک و amortization هنوز انجام نشده است."));
        ratios.Add(R("ROIC", "بازده سرمایه‌گذاری‌شده", "سودآوری", nopat.HasValue && investedCapital.HasValue ? Divide(nopat.Value * 100m, investedCapital.Value) : null, "%",
            "NOPAT ÷ سرمایه‌گذاری‌شده × ۱۰۰", "بازده پس از مالیات عملیات نسبت به سرمایه به‌کارگرفته‌شده",
            nopat.HasValue && investedCapital.HasValue ? null : "برای ROIC، مالیات عملیاتی و بدهی بهره‌دار باید نگاشت شود."));
        ratios.Add(R("EVA", "ارزش افزوده اقتصادی", "ارزش‌آفرینی", nopat.HasValue && x.Wacc.HasValue && investedCapital.HasValue
                ? nopat.Value - x.Wacc.Value * investedCapital.Value : null, "ریال",
            "NOPAT − (WACC × سرمایه‌گذاری‌شده)", "سود اقتصادی پس از کسر هزینه فرصت سرمایه",
            nopat.HasValue && x.Wacc.HasValue && investedCapital.HasValue ? null : "NOPAT، سرمایه‌گذاری‌شده و نرخ WACC هنوز کامل ثبت نشده‌اند."));
        var roeForGrowth = Divide(x.NetProfit, x.AverageEquity);
        var retentionForGrowth = payoutRatio.HasValue ? 1m - payoutRatio.Value / 100m : (decimal?)null;
        var sustainableGrowthBase = roeForGrowth.HasValue && retentionForGrowth.HasValue
            ? roeForGrowth.Value * retentionForGrowth.Value : (decimal?)null;
        ratios.Add(R("SUSTAINABLE_GROWTH", "نرخ رشد پایدار", "رشد",
            sustainableGrowthBase.HasValue ? Divide(sustainableGrowthBase.Value * 100m, 1m - sustainableGrowthBase.Value) : null, "%",
            "(ROE × نسبت نگهداشت سود) ÷ (۱ − ROE × نسبت نگهداشت سود) × ۱۰۰",
            "نرخ رشد پایدار با فرض ثبات ساختار مالی و عدم انتشار سهام جدید",
            sustainableGrowthBase.HasValue ? null : "برای محاسبه، ROE و نسبت نگهداشت سود باید قابل اتکا باشند."));
        ratios.Add(R("SALES_GROWTH", "رشد فروش نسبت به دوره قبل", "رشد", Growth(x.NetSales, x.PreviousPeriodSales), "%",
            "(فروش دوره جاری − فروش دوره قبل) ÷ فروش دوره قبل × ۱۰۰", "روند رشد فروش نسبت به آخرین دوره مالی دارای سند"));
        ratios.Add(R("NET_PROFIT_GROWTH", "رشد سود خالص نسبت به دوره قبل", "رشد", Growth(x.NetProfit, x.PreviousPeriodNetProfit), "%",
            "(سود خالص جاری − سود خالص دوره قبل) ÷ سود خالص دوره قبل × ۱۰۰", "روند تغییر سودآوری نسبت به دوره قبل"));
        ratios.Add(R("ASSET_GROWTH", "رشد کل دارایی نسبت به دوره قبل", "رشد", Growth(x.TotalAssets, x.PreviousPeriodTotalAssets), "%",
            "(کل دارایی جاری − کل دارایی دوره قبل) ÷ کل دارایی دوره قبل × ۱۰۰", "روند توسعه یا انقباض ترازنامه"));
        ratios.Add(R("ALTMAN_Z_PRIME", "امتیاز ریسک درماندگی Altman Z′", "مدل‌های پیشرفته", altmanZPrime, "امتیاز",
            "۰٫۷۱۷×WC/TA + ۰٫۸۴۷×RE/TA + ۳٫۱۰۷×EBIT/TA + ۰٫۴۲۰×Equity/Liabilities + ۰٫۹۹۸×Sales/TA",
            "در مدل شرکت تولیدی خصوصی: بالاتر از ۲٫۹۰ ناحیه امن، ۱٫۲۳ تا ۲٫۹۰ ناحیه خاکستری و کمتر از ۱٫۲۳ ناحیه پرریسک؛ فقط ابزار غربالگری است.",
            altmanZPrime.HasValue ? null : "برای این مدل، نگاشت سود انباشته و مانده‌های معتبر ترازنامه لازم است."));
        ratios.Add(R("DEFENSIVE_INTERVAL", "دوره دفاعی نقدینگی", "نقدینگی", null, "روز",
            "(وجه نقد + مطالبات قابل وصول + سرمایه‌گذاری کوتاه‌مدت) ÷ هزینه نقدی روزانه",
            "تعداد روزهای قابل پوشش با دارایی‌های بسیار نقدشونده",
            "هزینه‌های نقدی روزانه و مطالبات قابل وصول باید جداگانه طبقه‌بندی شوند."));
        ratios.Add(R("FIXED_CHARGE_COVERAGE", "پوشش هزینه‌های ثابت", "اهرم مالی", null, "برابر",
            "(EBIT + اجاره ثابت) ÷ (بهره + اجاره ثابت)",
            "توان پوشش بهره و تعهدات ثابت قراردادی",
            "اطلاعات اجاره‌های ثابت و تعهدات قراردادی در دفتر مالی تفکیک نشده است."));
        ratios.Add(R("CFO_CURRENT_LIABILITIES", "جریان نقد عملیاتی به بدهی جاری", "جریان نقدی", x.OperatingCashFlow.HasValue ? Divide(x.OperatingCashFlow.Value, x.CurrentLiabilities) : null, "برابر",
            "جریان نقد عملیاتی ÷ بدهی جاری", "پوشش بدهی کوتاه‌مدت از جریان نقد واقعی",
            x.OperatingCashFlow.HasValue ? null : "صورت جریان وجوه نقد هنوز از دفتر کل استخراج نشده است."));
        ratios.Add(R("CFO_DEBT", "جریان نقد عملیاتی به بدهی بهره‌دار", "جریان نقدی", x.OperatingCashFlow.HasValue && x.InterestBearingDebt.HasValue
                ? Divide(x.OperatingCashFlow.Value, x.InterestBearingDebt.Value) : null, "برابر",
            "جریان نقد عملیاتی ÷ بدهی بهره‌دار", "توان بازپرداخت بدهی از جریان نقد عملیات",
            x.OperatingCashFlow.HasValue && x.InterestBearingDebt.HasValue ? null : "جریان نقد عملیاتی یا بدهی بهره‌دار در دسترس نیست."));
        ratios.Add(R("CFO_MARGIN", "حاشیه جریان نقد عملیاتی", "جریان نقدی", x.OperatingCashFlow.HasValue ? Divide(x.OperatingCashFlow.Value * 100m, x.NetSales) : null, "%",
            "جریان نقد عملیاتی ÷ فروش خالص × ۱۰۰", "تبدیل فروش حسابداری به وجه نقد عملیاتی",
            x.OperatingCashFlow.HasValue ? null : "صورت جریان وجوه نقد هنوز استخراج نشده است."));
        ratios.Add(R("CFO_INTEREST_COVERAGE", "پوشش بهره بر مبنای جریان نقد", "جریان نقدی", x.OperatingCashFlow.HasValue ? Divide(x.OperatingCashFlow.Value, x.InterestExpense) : null, "برابر",
            "جریان نقد عملیاتی ÷ هزینه بهره", "توان پرداخت بهره با جریان نقد واقعی",
            x.OperatingCashFlow.HasValue ? null : "جریان نقد عملیاتی هنوز استخراج نشده است."));
        ratios.Add(R("CAPEX_COVERAGE", "پوشش مخارج سرمایه‌ای", "جریان نقدی", x.OperatingCashFlow.HasValue && x.CapitalExpenditures.HasValue
                ? Divide(x.OperatingCashFlow.Value, x.CapitalExpenditures.Value) : null, "برابر",
            "جریان نقد عملیاتی ÷ مخارج سرمایه‌ای", "توان تأمین سرمایه‌گذاری ثابت از عملیات",
            x.OperatingCashFlow.HasValue && x.CapitalExpenditures.HasValue ? null : "جریان نقد عملیاتی و مخارج سرمایه‌ای تفکیک نشده‌اند."));
        ratios.Add(R("FCF_MARGIN", "حاشیه جریان نقد آزاد", "جریان نقدی", freeCashFlow.HasValue ? Divide(freeCashFlow.Value * 100m, x.NetSales) : null, "%",
            "(جریان نقد عملیاتی − مخارج سرمایه‌ای) ÷ فروش × ۱۰۰", "نقد آزاد ایجادشده پس از نگهداری و توسعه دارایی‌ها",
            freeCashFlow.HasValue ? null : "جریان نقد عملیاتی و مخارج سرمایه‌ای در دسترس نیست."));
        ratios.Add(R("PIOTROSKI_F_SCORE", "امتیاز بنیادین Piotroski F", "مدل‌های پیشرفته", null, "امتیاز از ۹",
            "۹ علامت سودآوری، کیفیت سود، اهرم، نقدینگی و کارایی", "غربالگری قدرت بنیادین با مقایسه دو دوره مالی",
            "به دو دوره قابل مقایسه، جریان نقد عملیاتی و اطلاعات تغییر سرمایه نیاز دارد."));
        ratios.Add(R("BENEISH_M_SCORE", "امتیاز غربالگری Beneish M", "مدل‌های پیشرفته", null, "امتیاز",
            "ترکیب ۸ شاخص تغییر مطالبات، حاشیه، کیفیت دارایی، رشد فروش، استهلاک، هزینه فروش، اهرم و اقلام تعهدی",
            "شاخص غربالگری ریسک دستکاری سود؛ به‌تنهایی اثبات‌کننده تخلف نیست.",
            "به داده‌های دو سال و نگاشت تفصیلی مطالبات، دارایی ثابت، استهلاک و هزینه‌های فروش نیاز دارد."));
        ratios.Add(R("EV_EBITDA", "ارزش بنگاه به EBITDA", "ارزش بازار", null, "برابر",
            "ارزش بنگاه ÷ EBITDA", "ارزش‌گذاری مبتنی بر سود عملیاتی نقدی",
            "ارزش بازار سهام و بدهی خالص برای شرکت خصوصی ثبت نشده است."));
        ratios.Add(R("PRICE_TO_BOOK", "نسبت قیمت به ارزش دفتری", "ارزش بازار", null, "برابر",
            "ارزش بازار حقوق مالکانه ÷ حقوق مالکانه دفتری", "مقایسه ارزش بازار با ارزش دفتری سرمایه",
            "شرکت در این سامانه داده ارزش بازار سهام ندارد."));

        ratios.Add(R("PAYOUT", "نسبت تقسیم سود", "سیاست تقسیم سود", payoutRatio, "%",
            "سود تقسیمی ÷ سود خالص × ۱۰۰", "سهم سود خالص توزیع‌شده میان مالکان",
            payoutRatio.HasValue ? null : "سرفصل سود تقسیمی یا سود منتسب به مالکان هنوز نگاشت نشده است."));

        ratios.Add(MarketRatio("PE", "نسبت قیمت به سود", DivideNullable(x.MarketCapitalization, x.EarningsAttributableToOwners),
            "برابر", "ارزش بازار ÷ سود منتسب به مالکان"));
        ratios.Add(MarketRatio("PS", "نسبت قیمت به فروش", DivideNullable(x.MarketCapitalization, x.SalesForMarketMultiple),
            "برابر", "ارزش بازار ÷ فروش"));


        ratios.Add(R("LONG_TERM_DEBT_TO_CAPITAL", "بدهی غیرجاری به سرمایه", "ساختار سرمایه", Divide(longTermLiabilities * 100m, longTermLiabilities + x.TotalEquity), "%", "بدهی غیرجاری ÷ (بدهی غیرجاری + حقوق مالکانه) × ۱۰۰", "وزن تأمین مالی بلندمدت بدهی‌محور در سرمایه پایدار"));
        ratios.Add(R("CASH_TO_TOTAL_LIABILITIES", "وجه نقد به کل بدهی‌ها", "نقدینگی", Divide(x.CashAndCashEquivalents * 100m, x.TotalLiabilities), "%", "وجه نقد و معادل نقد ÷ کل بدهی‌ها × ۱۰۰", "پوشش بدهی‌های کل با منابع نقد فوری"));
        ratios.Add(R("CASH_TO_INTEREST_BEARING_DEBT", "وجه نقد به بدهی بهره‌دار", "نقدینگی", x.InterestBearingDebt.HasValue ? Divide(x.CashAndCashEquivalents * 100m, x.InterestBearingDebt.Value) : null, "%", "وجه نقد و معادل نقد ÷ بدهی بهره‌دار × ۱۰۰", "توان پوشش بدهی‌های مالی با وجه نقد موجود", x.InterestBearingDebt.HasValue ? null : "نگاشت بدهی بهره‌دار انجام نشده است."));
        ratios.Add(R("NET_DEBT_TO_EQUITY", "بدهی خالص به حقوق مالکانه", "ساختار سرمایه", x.InterestBearingDebt.HasValue ? Divide((x.InterestBearingDebt.Value - x.CashAndCashEquivalents) * 100m, x.TotalEquity) : null, "%", "(بدهی بهره‌دار − وجه نقد) ÷ حقوق مالکانه × ۱۰۰", "اهرم خالص پس از کسر نقدینگی مازاد", x.InterestBearingDebt.HasValue ? null : "نگاشت بدهی بهره‌دار انجام نشده است."));
        ratios.Add(R("INTEREST_BEARING_DEBT_TO_CAPITAL", "بدهی بهره‌دار به سرمایه", "ساختار سرمایه", x.InterestBearingDebt.HasValue ? Divide(x.InterestBearingDebt.Value * 100m, x.InterestBearingDebt.Value + x.TotalEquity) : null, "%", "بدهی بهره‌دار ÷ (بدهی بهره‌دار + حقوق مالکانه) × ۱۰۰", "سهم منابع مالی دارای هزینه بهره در سرمایه", x.InterestBearingDebt.HasValue ? null : "نگاشت بدهی بهره‌دار انجام نشده است."));
        ratios.Add(R("FIXED_ASSETS_TO_TOTAL_ASSETS", "دارایی ثابت به کل دارایی", "فعالیت", Divide(x.AverageFixedAssets * 100m, x.AverageTotalAssets), "%", "متوسط دارایی ثابت ÷ متوسط کل دارایی × ۱۰۰", "شدت دارایی ثابت و سرمایه‌بر بودن ساختار عملیات"));
        ratios.Add(R("INVENTORY_TO_SALES", "موجودی کالا به فروش", "فعالیت", Divide(x.AverageInventory * 100m, x.NetSales), "%", "متوسط موجودی کالا ÷ فروش خالص × ۱۰۰", "میزان سرمایه محبوس در موجودی نسبت به فروش"));
        ratios.Add(R("RECEIVABLES_TO_SALES", "مطالبات به فروش", "فعالیت", Divide(x.AverageReceivables * 100m, x.NetSales), "%", "متوسط مطالبات تجاری ÷ فروش خالص × ۱۰۰", "شدت اعتباردهی و سرمایه محبوس در مطالبات"));
        ratios.Add(R("PAYABLES_TO_SALES", "پرداختنی تجاری به فروش", "فعالیت", Divide(x.AveragePayables * 100m, x.NetSales), "%", "متوسط پرداختنی تجاری ÷ فروش خالص × ۱۰۰", "میزان اتکا به اعتبار تأمین‌کنندگان در مقیاس فروش"));
        ratios.Add(R("WORKING_CAPITAL_TO_SALES", "سرمایه در گردش به فروش", "نقدینگی", x.AverageWorkingCapital.HasValue ? Divide(x.AverageWorkingCapital.Value * 100m, x.NetSales) : null, "%", "متوسط سرمایه در گردش ÷ فروش خالص × ۱۰۰", "نیاز سرمایه در گردش به ازای مقیاس فروش", x.AverageWorkingCapital.HasValue ? null : "مانده افتتاحیه و اختتامیه سرمایه در گردش آماده نیست."));
        ratios.Add(R("PRETAX_MARGIN", "حاشیه سود پیش از مالیات", "سودآوری", profitBeforeTax.HasValue ? Divide(profitBeforeTax.Value * 100m, x.NetSales) : null, "%", "سود پیش از مالیات ÷ فروش خالص × ۱۰۰", "سودآوری پس از هزینه مالی و پیش از مالیات", profitBeforeTax.HasValue ? null : "سود پیش از مالیات از اسناد تفکیک نشده است."));
        ratios.Add(R("EBIT_MARGIN", "حاشیه سود EBIT", "سودآوری", Divide(x.OperatingProfit * 100m, x.NetSales), "%", "سود قبل از بهره و مالیات ÷ فروش خالص × ۱۰۰", "قدرت سودآوری عملیاتی مستقل از ساختار تأمین مالی و مالیات"));
        ratios.Add(R("RETURN_ON_TOTAL_CAPITAL", "بازده کل سرمایه", "سودآوری", x.InterestBearingDebt.HasValue ? Divide(x.OperatingProfit * 100m, x.InterestBearingDebt.Value + x.AverageEquity) : null, "%", "EBIT ÷ (بدهی بهره‌دار + متوسط حقوق مالکانه) × ۱۰۰", "بازده عملیاتی منابع تأمین‌کننده سرمایه", x.InterestBearingDebt.HasValue ? null : "برای محاسبه، بدهی بهره‌دار باید نگاشت شود."));
        ratios.Add(R("GROSS_PROFIT_TO_OPERATING_EXPENSES", "پوشش هزینه عملیاتی از سود ناخالص", "سودآوری", x.OperatingExpenses.HasValue ? Divide(x.GrossProfit, x.OperatingExpenses.Value) : null, "برابر", "سود ناخالص ÷ هزینه‌های عملیاتی", "میزان پوشش هزینه‌های عملیاتی از سود ناخالص", x.OperatingExpenses.HasValue ? null : "نگاشت هزینه‌های عملیاتی کامل نیست."));
        ratios.Add(R("OPERATING_EXPENSE_TO_GROSS_PROFIT", "هزینه عملیاتی به سود ناخالص", "سودآوری", x.OperatingExpenses.HasValue ? Divide(x.OperatingExpenses.Value * 100m, x.GrossProfit) : null, "%", "هزینه‌های عملیاتی ÷ سود ناخالص × ۱۰۰", "سهم هزینه‌های عملیاتی از ظرفیت سود ناخالص", x.OperatingExpenses.HasValue ? null : "نگاشت هزینه‌های عملیاتی کامل نیست."));
        ratios.Add(R("RETENTION_RATIO", "نسبت نگهداشت سود", "سیاست تقسیم سود", payoutRatio.HasValue ? 100m - payoutRatio.Value : null, "%", "۱۰۰٪ − نسبت تقسیم سود", "سهم سود خالص باقی‌مانده برای سرمایه‌گذاری مجدد", payoutRatio.HasValue ? null : "سود تقسیمی و سود خالص برای دوره نیاز به نگاشت دارند."));
        ratios.Add(R("DIVIDEND_COVERAGE", "ضریب پوشش سود تقسیمی", "سیاست تقسیم سود", DivideNullable(x.NetIncomeForDividend, x.DividendsDeclared), "برابر", "سود خالص قابل انتساب ÷ سود تقسیمی", "چند بار سود دوره، سود نقدی توزیع‌شده را پوشش می‌دهد"));
        ratios.Add(R("INTERNAL_GROWTH_RATE", "نرخ رشد داخلی", "رشد", netMargin.HasValue && assetTurnover.HasValue && payoutRatio.HasValue ? Divide((netMargin.Value * assetTurnover.Value * (1m - payoutRatio.Value / 100m)) * 100m, 1m - netMargin.Value * assetTurnover.Value * (1m - payoutRatio.Value / 100m)) : null, "%", "(ROA × نسبت نگهداشت سود) ÷ (۱ − ROA × نسبت نگهداشت سود) × ۱۰۰", "حداکثر رشد دارایی قابل تأمین از سود نگه‌داشته‌شده بدون تأمین مالی خارجی", payoutRatio.HasValue ? null : "نسبت تقسیم سود و داده‌های سودآوری باید کامل باشند."));

        return ratios;
    }

    private static decimal? DivideNullable(decimal? numerator, decimal? denominator)
        => numerator is decimal n && denominator is decimal d && n >= 0m && d > 0m ? n / d : null;

    private static FinanceRatioResult MarketRatio(string code, string name, decimal? value, string unit, string formula)
        => new(code, name, "ارزش بازار", value, unit, formula,
            "فقط با اطلاعات معتبر بازار سرمایه قابل محاسبه است", value.HasValue,
            value.HasValue ? null : "اطلاعات ارزش بازار، سهام یا سود تقسیمی در سامانه ثبت نشده است.");
}
