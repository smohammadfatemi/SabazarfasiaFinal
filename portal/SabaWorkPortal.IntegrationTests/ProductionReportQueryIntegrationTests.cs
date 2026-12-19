using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class ProductionReportQueryIntegrationTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
        ?? throw new InvalidOperationException("ConnectionStrings__Portal must point to a disposable SQL Server integration database.");

    [Fact]
    public async Task ProductionReportTemplates_TranslateAndExecuteOnSqlServer()
    {
        var companyId = Random.Shared.Next(1_000_000, 2_000_000_000);
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.EnableRetryOnFailure())
            .Options;

        await using var db = new PortalDbContext(options, new TestCompanyScope(companyId));
        var from = DateTime.UtcNow.Date.AddDays(-30);
        var to = DateTime.UtcNow.Date.AddDays(1);

        var orders = await db.ProductionOrders.AsNoTracking()
            .Where(order => order.CompanyId == companyId
                && order.PlannedStartUtc >= from
                && order.PlannedStartUtc < to)
            .Join(db.InventoryItems.AsNoTracking(),
                order => new { order.CompanyId, Id = order.ProductItemId },
                item => new { item.CompanyId, Id = item.Id },
                (order, item) => new
                {
                    order.OrderNumber,
                    order.Status,
                    item.Sku,
                    item.Name,
                    order.PlannedQuantity,
                    order.GoodQuantity,
                    order.ScrapQuantity,
                    order.ReworkQuantity
                })
            .Take(25).ToListAsync();

        var issues = await db.ProductionMaterialIssues.AsNoTracking()
            .Where(issue => issue.CompanyId == companyId
                && issue.IssuedAtUtc >= from
                && issue.IssuedAtUtc < to)
            .Join(db.ProductionOrders.AsNoTracking(),
                issue => new { issue.CompanyId, Id = issue.ProductionOrderId },
                order => new { order.CompanyId, Id = order.Id },
                (issue, order) => new { issue, order })
            .Join(db.InventoryItems.AsNoTracking(),
                pair => new { pair.issue.CompanyId, Id = pair.issue.ComponentItemId },
                item => new { item.CompanyId, Id = item.Id },
                (pair, item) => new
                {
                    pair.order.OrderNumber,
                    pair.issue.ValuationMethod,
                    item.Sku,
                    item.Name,
                    pair.issue.Quantity,
                    pair.issue.ExtendedCost,
                    pair.issue.CurrencyCode,
                    pair.issue.InventoryLotId
                })
            .Take(25).ToListAsync();

        var costs = await db.ProductionCostEntries.AsNoTracking()
            .Where(cost => cost.CompanyId == companyId
                && cost.OccurredAtUtc >= from
                && cost.OccurredAtUtc < to)
            .Join(db.ProductionOrders.AsNoTracking(),
                cost => new { cost.CompanyId, Id = cost.ProductionOrderId },
                order => new { order.CompanyId, Id = order.Id },
                (cost, order) => new
                {
                    order.OrderNumber,
                    cost.Category,
                    cost.Description,
                    cost.QuantitySnapshot,
                    cost.Amount,
                    cost.CurrencyCode,
                    cost.UnitRateSnapshot
                })
            .Take(25).ToListAsync();

        var unitSummary = await db.ProductionOrders.AsNoTracking()
            .Where(order => order.CompanyId == companyId && order.Status != ProductionOrderStatus.Cancelled)
            .Join(db.InventoryItems.AsNoTracking(),
                order => new { order.CompanyId, Id = order.ProductItemId },
                item => new { item.CompanyId, Id = item.Id },
                (order, item) => new { item.Unit, order.GoodQuantity, order.ScrapQuantity })
            .GroupBy(x => x.Unit)
            .Select(group => new
            {
                Unit = group.Key,
                Good = group.Sum(x => x.GoodQuantity),
                Scrap = group.Sum(x => x.ScrapQuantity)
            })
            .OrderBy(x => x.Unit)
            .ToListAsync();

        var statusSummary = await db.ProductionOrders.AsNoTracking()
            .Where(order => order.CompanyId == companyId)
            .GroupBy(order => order.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .OrderByDescending(x => x.Count).ToListAsync();

        var connectors = await db.CompanyIntegrationConnections.AsNoTracking().ToListAsync();

        Assert.Empty(orders);
        Assert.Empty(issues);
        Assert.Empty(costs);
        Assert.Empty(unitSummary);
        Assert.Empty(statusSummary);
        Assert.Empty(connectors);
    }
}