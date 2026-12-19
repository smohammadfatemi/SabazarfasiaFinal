using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public sealed class StandaloneMigrationTests
{
    [Fact]
    public async Task Applies_Initial_Migration_And_Persists_Independent_Product_Records()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UmiMomDbContext>().UseSqlite(connection).Options;
        await using var db = new UmiMomDbContext(options);

        await db.Database.MigrateAsync();

        db.Projects.Add(new InvestmentProject { Code = "MIG-001", Title = "Migration test", CurrencyCode = "IRR", HorizonPeriods = 2 });
        db.OrderEconomicCases.Add(new OrderEconomicCase
        {
            Code = "ORD-MIG-001", Title = "Order migration test", CurrencyCode = "IRR",
            Quantity = 10, NetUnitPrice = 100, VariableUnitCost = 40, IncrementalFixedCost = 0,
            OpportunityCost = 0, FinancingCost = 0, ExpectedRiskLoss = 0, TargetProfit = 0,
            WorkingCapitalNeed = 0, AvailableLiquidity = 0, BottleneckHoursRequired = 1,
            BottleneckHoursAvailable = 1, CapacityFeasible = true, DeliveryFeasible = true, HardBlocker = false
        });
        await db.SaveChangesAsync();

        Assert.Equal(1, await db.Projects.CountAsync());
        Assert.Equal(1, await db.OrderEconomicCases.CountAsync());
        Assert.Single(await db.Database.GetAppliedMigrationsAsync());
    }
}
