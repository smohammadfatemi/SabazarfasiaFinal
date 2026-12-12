using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MaintenanceProductionLinkTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context(int? companyId = 41)
        => new(new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options, new Scope(companyId));

    [Fact]
    public void MaintenanceAsset_DefaultsToInService()
    {
        var asset = new MaintenanceAsset
        {
            AssetCode = "ASSET-01",
            Name = "Machine",
            CreatedByUserId = "user-1"
        };

        Assert.Equal(MaintenanceAssetOperationalStatus.InService, asset.OperationalStatus);
    }

    [Fact]
    public void ProductionWorkCenter_MaintenanceAssetForeignKeyIsCompanyScopedAndOptional()
    {
        using var db = Context();
        var fk = db.Model.FindEntityType(typeof(ProductionWorkCenter))!
            .GetForeignKeys()
            .Single(x => x.Properties.Any(p => p.Name == nameof(ProductionWorkCenter.MaintenanceAssetId)));

        Assert.True(fk.IsRequired == false);
        Assert.Equal(
            new[] { nameof(ProductionWorkCenter.CompanyId), nameof(ProductionWorkCenter.MaintenanceAssetId) },
            fk.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(MaintenanceAsset.CompanyId), nameof(MaintenanceAsset.Id) },
            fk.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
    }

    [Fact]
    public async Task LegacyUnlinkedWorkCentersRemainValidAndTenantScoped()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyA = new PortalDbContext(
            new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(database).Options, new Scope(41)))
        {
            companyA.ProductionWorkCenters.Add(new ProductionWorkCenter
            {
                CompanyId = 999,
                Code = "LEGACY-01",
                Name = "Legacy work center",
                MaintenanceAssetId = null
            });
            await companyA.SaveChangesAsync();
        }

        await using var companyB = new PortalDbContext(
            new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(database).Options, new Scope(42));
        Assert.Empty(await companyB.ProductionWorkCenters.ToListAsync());
    }
}
