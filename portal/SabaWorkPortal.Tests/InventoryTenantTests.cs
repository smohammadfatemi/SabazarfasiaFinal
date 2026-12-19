using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class InventoryTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string name, int? companyId)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new TestCompanyScope(companyId));

    [Fact]
    public async Task InventoryQueries_IsolateCompaniesAcrossAllLedgerTables()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var one = CreateContext(name, 1))
        {
            var item = new InventoryItem { Sku = "SKU-1", Name = "کالای یک", Unit = "عدد" };
            var location = new WarehouseLocation { Code = "WH-1", Name = "انبار یک" };
            one.InventoryItems.Add(item);
            one.WarehouseLocations.Add(location);
            await one.SaveChangesAsync();
            one.InventoryMovements.Add(new InventoryMovement
            {
                InventoryItemId = item.Id, WarehouseLocationId = location.Id,
                Type = InventoryMovementType.Receipt, Quantity = 12m, CreatedByUserId = "u1"
            });
            await one.SaveChangesAsync();
        }

        await using (var two = CreateContext(name, 2))
        {
            var item = new InventoryItem { Sku = "SKU-2", Name = "کالای دو", Unit = "عدد" };
            var location = new WarehouseLocation { Code = "WH-2", Name = "انبار دو" };
            two.InventoryItems.Add(item);
            two.WarehouseLocations.Add(location);
            await two.SaveChangesAsync();
            two.InventoryMovements.Add(new InventoryMovement
            {
                InventoryItemId = item.Id, WarehouseLocationId = location.Id,
                Type = InventoryMovementType.Receipt, Quantity = 20m, CreatedByUserId = "u2"
            });
            await two.SaveChangesAsync();
        }

        await using var selected = CreateContext(name, 1);
        Assert.Equal("SKU-1", Assert.Single(await selected.InventoryItems.AsNoTracking().ToListAsync()).Sku);
        Assert.Equal("WH-1", Assert.Single(await selected.WarehouseLocations.AsNoTracking().ToListAsync()).Code);
        var movement = Assert.Single(await selected.InventoryMovements.AsNoTracking().ToListAsync());
        Assert.Equal(12m, movement.Quantity);
        Assert.Equal(1, movement.CompanyId);
    }


    [Fact]
    public async Task InventoryLots_AreIsolatedAndLinkedToTheirOwnItem()
    {
        var name = Guid.NewGuid().ToString("N");
        long lotId;
        int itemId;
        await using (var tenant = CreateContext(name, 11))
        {
            var item = new InventoryItem { Sku = "RAW-AL", Name = "Aluminium", Unit = "g" };
            tenant.InventoryItems.Add(item);
            await tenant.SaveChangesAsync();
            itemId = item.Id;
            var lot = new InventoryLot
            {
                InventoryItemId = item.Id,
                LotCode = "LOT-RAW-0001",
                SupplierName = "Supplier A",
                SupplierLotCode = "SUP-0001",
                QualityStatus = InventoryLotQualityStatus.Quarantined,
                CreatedByUserId = "u11"
            };
            tenant.InventoryLots.Add(lot);
            await tenant.SaveChangesAsync();
            lotId = lot.Id;
            tenant.InventoryMovements.Add(new InventoryMovement
            {
                InventoryItemId = item.Id, InventoryLotId = lot.Id,
                WarehouseLocationId = 1, Type = InventoryMovementType.Receipt,
                Quantity = 0.001m, CreatedByUserId = "u11"
            });
            await tenant.SaveChangesAsync();
        }

        await using (var other = CreateContext(name, 12))
        {
            other.InventoryItems.Add(new InventoryItem { Sku = "RAW-STEEL", Name = "Steel", Unit = "g" });
            await other.SaveChangesAsync();
            Assert.Empty(await other.InventoryLots.AsNoTracking().ToListAsync());
        }

        await using var selected = CreateContext(name, 11);
        var lotResult = Assert.Single(await selected.InventoryLots.AsNoTracking().ToListAsync());
        Assert.Equal(lotId, lotResult.Id);
        Assert.Equal(itemId, lotResult.InventoryItemId);
        var movement = Assert.Single(await selected.InventoryMovements.AsNoTracking().ToListAsync());
        Assert.Equal(lotId, movement.InventoryLotId);
        Assert.Equal(0.001m, movement.Quantity);
    }

    [Fact]
    public async Task InventoryLotWrites_AreStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 17);
        var item = new InventoryItem { Sku = "RAW-17", Name = "Raw material", Unit = "g" };
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();
        var lot = new InventoryLot
        {
            CompanyId = 999, InventoryItemId = item.Id, LotCode = "LOT-17",
            CreatedByUserId = "u17"
        };
        db.InventoryLots.Add(lot);
        await db.SaveChangesAsync();
        Assert.Equal(17, lot.CompanyId);
    }

    [Fact]
    public async Task InventoryWrites_AreStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var item = new InventoryItem { CompanyId = 999, Sku = "SKU-STAMP", Name = "کالای آزمایش", Unit = "عدد" };
        var location = new WarehouseLocation { CompanyId = 999, Code = "WH-STAMP", Name = "انبار آزمایش" };
        db.InventoryItems.Add(item);
        db.WarehouseLocations.Add(location);
        await db.SaveChangesAsync();

        var movement = new InventoryMovement
        {
            CompanyId = 999, InventoryItemId = item.Id, WarehouseLocationId = location.Id,
            Type = InventoryMovementType.Receipt, Quantity = 3m, CreatedByUserId = "u"
        };
        db.InventoryMovements.Add(movement);
        await db.SaveChangesAsync();

        Assert.Equal(7, item.CompanyId);
        Assert.Equal(7, location.CompanyId);
        Assert.Equal(7, movement.CompanyId);
    }

    [Fact]
    public void ForeignCompanyInventoryUpdate_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new InventoryItem { Id = 12, CompanyId = 9, Sku = "FOREIGN", Name = "کالای خارجی", Unit = "عدد" };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Name).CurrentValue = "دستکاری";
        db.Entry(foreign).Property(x => x.Name).IsModified = true;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksInventoryWrites()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(name, 3))
        {
            tenant.InventoryItems.Add(new InventoryItem { Sku = "SKU-3", Name = "کالای سوم", Unit = "عدد" });
            await tenant.SaveChangesAsync();
        }

        await using var noTenant = CreateContext(name, null);
        Assert.Empty(await noTenant.InventoryItems.AsNoTracking().ToListAsync());
        noTenant.InventoryItems.Add(new InventoryItem { Sku = "NO-TENANT", Name = "نباید ثبت شود", Unit = "عدد" });
        Assert.Throws<InvalidOperationException>(() => noTenant.SaveChanges());
    }
}

public sealed class InventoryMovementRulesTests
{
    [Theory]
    [InlineData(InventoryMovementType.Receipt, 5, 5)]
    [InlineData(InventoryMovementType.Issue, 5, -5)]
    [InlineData(InventoryMovementType.AdjustmentIncrease, 2.5, 2.5)]
    [InlineData(InventoryMovementType.AdjustmentDecrease, 2.5, -2.5)]
    public void SignedQuantity_UsesLedgerDirection(InventoryMovementType type, decimal quantity, decimal expected)
        => Assert.Equal(expected, InventoryMovementRules.SignedQuantity(type, quantity));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SignedQuantity_RejectsNonPositiveValues(decimal quantity)
        => Assert.Throws<ArgumentOutOfRangeException>(() => InventoryMovementRules.SignedQuantity(InventoryMovementType.Receipt, quantity));

    [Fact]
    public void TransferPair_PreservesTotalCompanyStock()
    {
        var outbound = InventoryMovementRules.SignedQuantity(InventoryMovementType.Issue, 17.25m);
        var inbound = InventoryMovementRules.SignedQuantity(InventoryMovementType.Receipt, 17.25m);
        Assert.Equal(0m, outbound + inbound);
    }
}