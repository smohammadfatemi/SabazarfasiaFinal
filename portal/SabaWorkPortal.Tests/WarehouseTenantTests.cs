using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class WarehouseTenantTests
{
    private sealed class Scope(int? id) : ICompanyScope
    {
        public int? CompanyId { get; } = id;
    }

    private static PortalDbContext Db(string name, int? id)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(id));

    [Fact]
    public async Task InventoryItemsAndLocations_AreIsolatedByCompany()
    {
        var name = Guid.NewGuid().ToString("N");
        await using (var a = Db(name, 1))
        {
            a.InventoryItems.Add(new() { Sku = "SKU-A", Name = "Item A" });
            a.WarehouseLocations.Add(new() { Code = "MAIN", Name = "Main A" });
            await a.SaveChangesAsync();
        }
        await using (var b = Db(name, 2))
        {
            b.InventoryItems.Add(new() { Sku = "SKU-B", Name = "Item B" });
            b.WarehouseLocations.Add(new() { Code = "MAIN", Name = "Main B" });
            await b.SaveChangesAsync();
        }

        await using var read = Db(name, 1);
        Assert.Equal("SKU-A", Assert.Single(await read.InventoryItems.ToListAsync()).Sku);
        Assert.Equal("Main A", Assert.Single(await read.WarehouseLocations.ToListAsync()).Name);
    }

    [Fact]
    public async Task InventoryMovement_IsStampedAndVisibleOnlyInsideItsCompany()
    {
        var name = Guid.NewGuid().ToString("N");
        int itemId;
        int locationId;
        await using (var seed = Db(name, 8))
        {
            var item = new InventoryItem { Sku = "RAW-001", Name = "Aluminium sheet" };
            var location = new WarehouseLocation { Code = "RAW", Name = "Raw materials" };
            seed.InventoryItems.Add(item);
            seed.WarehouseLocations.Add(location);
            await seed.SaveChangesAsync();
            itemId = item.Id;
            locationId = location.Id;
            seed.InventoryMovements.Add(new()
            {
                CompanyId = 999, InventoryItemId = itemId, WarehouseLocationId = locationId,
                Type = InventoryMovementType.Receipt, Quantity = 125.5m, CreatedByUserId = "user-a"
            });
            await seed.SaveChangesAsync();
        }

        await using var sameCompany = Db(name, 8);
        var movement = Assert.Single(await sameCompany.InventoryMovements.ToListAsync());
        Assert.Equal(8, movement.CompanyId);
        Assert.Equal(125.5m, movement.Quantity);

        await using var otherCompany = Db(name, 9);
        Assert.Empty(await otherCompany.InventoryMovements.ToListAsync());
    }

    [Fact]
    public async Task InventoryWrites_AreBlockedWithoutValidatedCompany()
    {
        await using var db = Db(Guid.NewGuid().ToString("N"), null);
        db.InventoryItems.Add(new() { Sku = "SKU-X", Name = "Unscoped item" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void MovementForeignKeys_AreCompositeAndTenantBound()
    {
        using var db = Db(Guid.NewGuid().ToString("N"), 1);
        var entity = db.Model.FindEntityType(typeof(InventoryMovement))!;
        var foreignKeys = entity.GetForeignKeys().ToArray();
        Assert.Contains(foreignKeys, fk => fk.Properties.Select(p => p.Name).SequenceEqual(new[] { "CompanyId", "InventoryItemId" }));
        Assert.Contains(foreignKeys, fk => fk.Properties.Select(p => p.Name).SequenceEqual(new[] { "CompanyId", "WarehouseLocationId" }));
    }
}
