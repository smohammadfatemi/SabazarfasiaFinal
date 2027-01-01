using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.ForeignTrade;

[Authorize]
public sealed class ProfitabilityModel(PortalDbContext db, ICompanyScope companyScope, MenuPermissionService menuPermissions, IConfiguration configuration) : PageModel
{
    public sealed record ProfitabilityRow(
        int Number, int ExportOrderId, string ContractNumber, string SalesOrderNumber,
        string CurrencyCode, decimal NetRevenue, decimal GoodsCost, decimal FreightCost,
        decimal InsuranceCost, decimal? RevenueBase, decimal? GoodsCostBase,
        decimal? FreightBase, decimal? InsuranceBase, decimal? BankFeeBase, decimal DirectCostsBase, decimal? IndicativeProfitBase,
        decimal? MarginPercent, bool HasMissingLotCost, bool HasMissingRate,
        bool HasPotentialBankFeeDoubleCount, int ShipmentCount, int ShipmentLineCount, DateTime? LastDepartureUtc);

    public IReadOnlyList<ProfitabilityRow> Rows { get; private set; } = [];
    public string BaseCurrencyLabel { get; private set; } = "واحد پایه مالی شرکت";
    public decimal? TotalRevenueBase { get; private set; }
    public decimal? TotalIndicativeProfitBase { get; private set; }
    public int IncompleteCount { get; private set; }
    public sealed record ProfitabilityInsight(string Severity, string Title, string Detail, string Action);
    public IReadOnlyList<ProfitabilityInsight> Insights { get; private set; } = [];

    public string? Error { get; private set; }

    private sealed record ShipmentData(int Id, int ForeignExportOrderId, decimal FreightAmount,
        string FreightCurrency, decimal InsuranceAmount, string InsuranceCurrency, DateTime? DepartureUtc);
    private sealed record LineData(int ShipmentId, decimal Quantity, decimal? UnitCost, string? CostCurrency);
    private sealed record BankFeeData(int ExportOrderId, int AllocationId, decimal AllocatedAmount, decimal BankFeeAmount, decimal RateToBaseSnapshot);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        BaseCurrencyLabel = (configuration["Finance:BaseCurrency"] ?? "IRR").Trim().ToUpperInvariant();
        if (BaseCurrencyLabel.Length != 3) BaseCurrencyLabel = "IRR";

        var orders = await (from export in db.ForeignExportOrders.AsNoTracking()
            join sales in db.SalesOrders.AsNoTracking()
                on new { export.CompanyId, SalesOrderId = export.SalesOrderId }
                equals new { sales.CompanyId, SalesOrderId = sales.Id }
            where export.CompanyId == companyId
            orderby export.CreatedAtUtc descending
            select new
            {
                export.Id, export.ExportContractNumber, sales.OrderNumber,
                sales.CurrencyCode, sales.Subtotal, sales.DiscountTotal
            }).Take(500).ToListAsync(ct);

        var shipments = await db.ForeignExportShipments.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status != ForeignExportShipmentStatus.Cancelled)
            .Select(x => new ShipmentData(x.Id, x.ForeignExportOrderId, x.FreightAmount,
                x.FreightCurrencyCode, x.InsuranceAmount, x.InsuranceCurrencyCode,
                x.ActualDepartureAtUtc ?? x.PlannedDepartureAtUtc ?? x.CreatedAtUtc))
            .ToListAsync(ct);

        var shipmentIds = shipments.Select(x => x.Id).ToArray();
        var lines = await (from line in db.ForeignExportShipmentLines.AsNoTracking()
            join lot in db.InventoryLots.AsNoTracking()
                on new { line.CompanyId, InventoryLotId = line.InventoryLotId ?? 0L }
                equals new { lot.CompanyId, InventoryLotId = lot.Id } into lotJoin
            from lot in lotJoin.DefaultIfEmpty()
            where line.CompanyId == companyId && shipmentIds.Contains(line.ShipmentId)
            select new LineData(line.ShipmentId, line.Quantity,
                lot == null ? null : (decimal?)lot.UnitCost,
                lot == null ? null : lot.CurrencyCode)
            ).ToListAsync(ct);

        var bankFeeRows = await (from allocation in db.ForeignExportExchangeAllocations.AsNoTracking()
            join commitment in db.ForeignExportExchangeCommitments.AsNoTracking()
                on new { allocation.CompanyId, CommitmentId = allocation.CommitmentId }
                equals new { commitment.CompanyId, CommitmentId = commitment.Id }
            where allocation.CompanyId == companyId
            select new BankFeeData(commitment.ForeignExportOrderId, allocation.Id,
                allocation.AllocatedAmount, allocation.BankFeeAmount, allocation.RateToBaseSnapshot))
            .ToListAsync(ct);
        var bankFeeAllocationIds = bankFeeRows.Select(x => x.AllocationId).ToArray();
        var bankFeeReversals = await db.ForeignExportExchangeAllocationReversals.AsNoTracking()
            .Where(x => x.CompanyId == companyId && bankFeeAllocationIds.Contains(x.AllocationId))
            .GroupBy(x => x.AllocationId)
            .Select(g => new { AllocationId = g.Key, Amount = g.Sum(x => x.ReversedAmount) })
            .ToDictionaryAsync(x => x.AllocationId, x => x.Amount, ct);
        var directCostTotals = await db.ForeignExportCosts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == ForeignExportCostStatus.Approved)
            .GroupBy(x => x.ForeignExportOrderId)
            .Select(g => new { ExportOrderId = g.Key, BaseAmount = g.Sum(x => x.BaseAmountSnapshot) })
            .ToDictionaryAsync(x => x.ExportOrderId, x => x.BaseAmount, ct);
        var bankChargeCostTotals = await db.ForeignExportCosts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == ForeignExportCostStatus.Approved
                && x.Category == ForeignExportCostCategory.BankCharges)
            .GroupBy(x => x.ForeignExportOrderId)
            .Select(g => new { ExportOrderId = g.Key, BaseAmount = g.Sum(x => x.BaseAmountSnapshot) })
            .ToDictionaryAsync(x => x.ExportOrderId, x => x.BaseAmount, ct);
        var rates = await db.FinanceExchangeRates.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsApproved && x.RateToBase > 0m)
            .OrderByDescending(x => x.EffectiveDate)
            .Select(x => new { x.CurrencyCode, x.EffectiveDate, x.RateToBase })
            .ToListAsync(ct);

        decimal? ConvertToBase(decimal amount, string? currency, DateTime? effectiveUtc)
        {
            if (amount == 0m) return 0m;
            if (string.IsNullOrWhiteSpace(currency)) return null;
            var code = currency.Trim().ToUpperInvariant();
            if (string.Equals(code, BaseCurrencyLabel, StringComparison.OrdinalIgnoreCase))
                return decimal.Round(amount, 4, MidpointRounding.AwayFromZero);
            var date = DateOnly.FromDateTime((effectiveUtc ?? DateTime.UtcNow).Date);
            var rate = rates.FirstOrDefault(x =>
                string.Equals(x.CurrencyCode, code, StringComparison.OrdinalIgnoreCase)
                && x.EffectiveDate <= date);
            return rate is null ? null : decimal.Round(amount * rate.RateToBase, 4, MidpointRounding.AwayFromZero);
        }

        var result = new List<ProfitabilityRow>();
        var number = 0;
        foreach (var order in orders)
        {
            number++;
            var orderShipments = shipments.Where(x => x.ForeignExportOrderId == order.Id).ToArray();
            var ids = orderShipments.Select(x => x.Id).ToHashSet();
            var orderLines = lines.Where(x => ids.Contains(x.ShipmentId)).ToArray();
            var netRevenue = Math.Max(0m, order.Subtotal - order.DiscountTotal);
            var departure = orderShipments.Where(x => x.DepartureUtc.HasValue)
                .Select(x => x.DepartureUtc!.Value).DefaultIfEmpty(DateTime.UtcNow).Max();

            var revenueBase = ConvertToBase(netRevenue, order.CurrencyCode, departure);
            var goodsCost = orderLines.Where(x => x.UnitCost.HasValue)
                .Sum(x => x.Quantity * x.UnitCost!.Value);
            var goodsCurrencyGroups = orderLines.Where(x => x.UnitCost.HasValue && !string.IsNullOrWhiteSpace(x.CostCurrency))
                .GroupBy(x => x.CostCurrency!, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var goodsBaseValues = goodsCurrencyGroups.Select(g =>
                ConvertToBase(g.Sum(x => x.Quantity * x.UnitCost!.Value), g.Key, departure)).ToArray();
            var hasMissingLotCost = orderLines.Length == 0 || orderLines.Any(x => !x.UnitCost.HasValue || string.IsNullOrWhiteSpace(x.CostCurrency));
            decimal? goodsCostBase = goodsBaseValues.Any(x => !x.HasValue) ? null
                : goodsBaseValues.Sum(x => x!.Value);

            var freightBaseParts = orderShipments.Select(x =>
                ConvertToBase(x.FreightAmount, x.FreightCurrency, x.DepartureUtc)).ToArray();
            var insuranceBaseParts = orderShipments.Select(x =>
                ConvertToBase(x.InsuranceAmount, x.InsuranceCurrency, x.DepartureUtc)).ToArray();
            decimal? freightBase = freightBaseParts.Any(x => !x.HasValue) ? null : freightBaseParts.Sum(x => x!.Value);
            decimal? insuranceBase = insuranceBaseParts.Any(x => !x.HasValue) ? null : insuranceBaseParts.Sum(x => x!.Value);
            var freightByCurrency = orderShipments.GroupBy(x => x.FreightCurrency, StringComparer.OrdinalIgnoreCase)
                .Select(g => (Currency: g.Key, Amount: g.Sum(x => x.FreightAmount))).ToArray();
            var insuranceByCurrency = orderShipments.GroupBy(x => x.InsuranceCurrency, StringComparer.OrdinalIgnoreCase)
                .Select(g => (Currency: g.Key, Amount: g.Sum(x => x.InsuranceAmount))).ToArray();
            var freightDisplay = freightByCurrency.Sum(x => x.Amount);
            var insuranceDisplay = insuranceByCurrency.Sum(x => x.Amount);
            var bankFeeBase = bankFeeRows.Where(x => x.ExportOrderId == order.Id).Sum(x => ForeignExportExchangeCalculator.NetBankFeeBase(x.BankFeeAmount, x.AllocatedAmount, bankFeeReversals.GetValueOrDefault(x.AllocationId), x.RateToBaseSnapshot));
            var directCostsBase = directCostTotals.GetValueOrDefault(order.Id);
            var hasPotentialBankFeeDoubleCount = bankFeeBase > 0m && bankChargeCostTotals.GetValueOrDefault(order.Id) > 0m;
            var hasMissingRate = !revenueBase.HasValue || !goodsCostBase.HasValue
                || freightBase is null || insuranceBase is null
                || freightByCurrency.Any(x => !ConvertToBase(x.Amount, x.Currency, departure).HasValue)
                || insuranceByCurrency.Any(x => !ConvertToBase(x.Amount, x.Currency, departure).HasValue);
            var profit = !hasMissingLotCost && !hasMissingRate && !hasPotentialBankFeeDoubleCount
                ? revenueBase!.Value - goodsCostBase!.Value - freightBase!.Value - insuranceBase!.Value - bankFeeBase - directCostsBase
                : (decimal?)null;
            decimal? margin = profit.HasValue && revenueBase > 0m
                ? decimal.Round(profit.Value / revenueBase.Value * 100m, 2) : null;

            result.Add(new ProfitabilityRow(number, order.Id, order.ExportContractNumber,
                order.OrderNumber, order.CurrencyCode, netRevenue, goodsCost, freightDisplay,
                insuranceDisplay, revenueBase, goodsCostBase, freightBase, insuranceBase, bankFeeBase, directCostsBase,
                profit, margin, hasMissingLotCost, hasMissingRate, hasPotentialBankFeeDoubleCount, orderShipments.Length,
                orderLines.Length, orderShipments.Length == 0 ? null : departure));
        }

        Rows = result;
        IncompleteCount = Rows.Count(x => !x.IndicativeProfitBase.HasValue);
        TotalRevenueBase = Rows.All(x => x.RevenueBase.HasValue)
            ? Rows.Sum(x => x.RevenueBase!.Value) : null;
        TotalIndicativeProfitBase = Rows.All(x => x.IndicativeProfitBase.HasValue)
            ? Rows.Sum(x => x.IndicativeProfitBase!.Value) : null;
        var insights = new List<ProfitabilityInsight>();
        var missingLots = Rows.Count(x => x.HasMissingLotCost);
        var missingRates = Rows.Count(x => x.HasMissingRate);
        var negativeMargins = Rows.Count(x => x.IndicativeProfitBase < 0m);
        var pendingCosts = await db.ForeignExportCosts.AsNoTracking().CountAsync(x => x.CompanyId == companyId && x.Status == ForeignExportCostStatus.Draft, ct);
        if (missingLots > 0)
            insights.Add(new("warning", "\u0628\u0647\u0627\u06cc \u062a\u0645\u0627\u0645\u200c\u0634\u062f\u0647 \u06a9\u0627\u0644\u0627 \u0646\u0627\u0642\u0635 \u0627\u0633\u062a",
                $"{missingLots} \u0642\u0631\u0627\u0631\u062f\u0627\u062f \u0628\u0647 \u0644\u0627\u062a \u0627\u0646\u0628\u0627\u0631\u06cc \u0628\u0627 \u0628\u0647\u0627\u06cc \u0642\u0627\u0628\u0644 \u0627\u0633\u062a\u0646\u0627\u062f \u0648\u0635\u0644 \u0646\u0634\u062f\u0647\u200c\u0627\u0646\u062f.",
                "\u0627\u0631\u062a\u0628\u0627\u0637 \u0644\u0627\u062a \u0648 \u0645\u062f\u0631\u06a9 \u062e\u0631\u06cc\u062f \u06cc\u0627 \u0633\u0646\u0627\u062f \u0628\u0647\u0627\u06cc \u062a\u0648\u0644\u06cc\u062f \u0631\u0627 \u062a\u06a9\u0645\u06cc\u0644 \u06a9\u0646\u06cc\u062f."));
        if (missingRates > 0)
            insights.Add(new("warning", "\u0646\u0631\u062e \u0627\u0631\u0632 \u062a\u0623\u06cc\u06cc\u062f\u0634\u062f\u0647 \u06a9\u0627\u0641\u06cc \u0646\u06cc\u0633\u062a",
                $"{missingRates} \u0642\u0631\u0627\u0631\u062f\u0627\u062f \u0628\u0647 \u062f\u0644\u06cc\u0644 \u0646\u0628\u0648\u062f \u0646\u0631\u062e \u0645\u0635\u0648\u0628 \u062f\u0631 \u062a\u0627\u0631\u06cc\u062e \u0645\u0628\u0646\u0627\u060c \u0633\u0648\u062f \u0642\u0627\u0628\u0644 \u0645\u062d\u0627\u0633\u0628\u0647 \u0646\u062f\u0627\u0631\u0646\u062f.",
                "\u0646\u0631\u062e \u0627\u0631\u0632 \u0628\u0627 \u0645\u0646\u0628\u0639 \u0648 \u062a\u0627\u0631\u06cc\u062e \u0645\u0631\u0628\u0648\u0637 \u0631\u0627 \u062b\u0628\u062a \u0648 \u062a\u0623\u06cc\u06cc\u062f \u06a9\u0646\u06cc\u062f."));
        if (pendingCosts > 0)
            insights.Add(new("warning", "\u0647\u0632\u06cc\u0646\u0647\u200c\u0647\u0627\u06cc \u0645\u0633\u062a\u0642\u06cc \u062f\u0631 \u0627\u0646\u062a\u0638\u0627\u0631 \u062a\u0623\u06cc\u06cc\u062f",
                $"{pendingCosts} \u0631\u062f\u06cc\u0641 \u0647\u0632\u06cc\u0646\u0647 \u0635\u0627\u062f\u0631\u0627\u062a\u06cc \u0647\u0646\u0648\u0632 \u062a\u0623\u06cc\u06cc\u062f \u0646\u0634\u062f\u0647 \u0648 \u062f\u0631 \u0633\u0648\u062f \u0645\u0634\u0627\u0631\u06a9\u062a \u0645\u0646\u0638\u0648\u0631 \u0646\u0634\u062f\u0647 \u0627\u0633\u062a.",
                "\u0627\u0633\u0646\u0627\u062f \u0647\u0632\u06cc\u0646\u0647 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u0648 \u067e\u0633 \u0627\u0632 \u06a9\u0646\u062a\u0631\u0644 \u0645\u0627\u0644\u06cc \u062a\u0623\u06cc\u06cc\u062f \u06a9\u0646\u06cc\u062f."));
        var possibleBankFeeDuplicates = Rows.Count(x => x.HasPotentialBankFeeDoubleCount);
        if (possibleBankFeeDuplicates > 0)
            insights.Add(new("warning", "\u0627\u062d\u062a\u0645\u0627\u0644 \u062f\u0648\u0628\u0627\u0631\u0647\u200c\u0634\u0645\u0627\u0631\u06cc \u06a9\u0627\u0631\u0645\u0632\u062f \u0628\u0627\u0646\u06a9\u06cc",
                $"{possibleBankFeeDuplicates} \u0642\u0631\u0627\u0631\u062f\u0627\u062f \u0647\u0645 \u06a9\u0627\u0631\u0645\u0632\u062f \u062f\u0631 \u062a\u062e\u0635\u06cc\u0635 \u0648\u0635\u0648\u0644 \u062f\u0627\u0631\u0646\u062f \u0648 \u0647\u0645 \u0631\u062f\u06cc\u0641 \u0647\u0632\u06cc\u0646\u0647 \u0628\u0627\u0646\u06a9\u06cc \u062a\u0623\u06cc\u06cc\u062f\u0634\u062f\u0647.",
                "\u0634\u0645\u0627\u0631\u0647 \u0641\u0627\u06a9\u062a\u0648\u0631 \u0648 \u0633\u0646\u062f \u0628\u0627\u0646\u06a9\u06cc \u0631\u0627 \u062a\u0637\u0628\u06cc\u0642 \u062f\u0647\u06cc\u062f\u061b \u0633\u0648\u062f \u062a\u0627 \u0631\u0641\u0639 \u0627\u0628\u0647\u0627\u0645 \u0646\u0645\u0627\u06cc\u0634 \u062f\u0627\u062f\u0647 \u0646\u0645\u06cc\u200c\u0634\u0648\u062f."));
        if (negativeMargins > 0)
            insights.Add(new("critical", "\u0633\u0648\u062f \u0645\u0634\u0627\u0631\u06a9\u062a \u0645\u0646\u0641\u06cc",
                $"{negativeMargins} \u0642\u0631\u0627\u0631\u062f\u0627\u062f \u067e\u0633 \u0627\u0632 \u06a9\u0633\u0631 \u0628\u0647\u0627\u06cc \u0644\u0627\u062a\u060c \u062d\u0645\u0644\u060c \u0628\u06cc\u0645\u0647 \u0648 \u06a9\u0627\u0631\u0645\u0632\u062f \u0628\u0627\u0646\u06a9\u06cc\u060c \u0633\u0648\u062f \u0645\u0634\u0627\u0631\u06a9\u062a \u0645\u0646\u0641\u06cc \u062f\u0627\u0631\u0646\u062f.",
                "\u0642\u06cc\u0645\u062a \u0641\u0631\u0648\u0634\u060c \u0627\u0646\u06a9\u0648\u062a\u0631\u0645\u0632\u060c \u0645\u0633\u06cc\u0631 \u062d\u0645\u0644 \u0648 \u0628\u0647\u0627\u06cc \u062e\u0631\u06cc\u062f \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc \u06a9\u0646\u06cc\u062f."));
        Insights = insights;
        return Page();
    }
}
