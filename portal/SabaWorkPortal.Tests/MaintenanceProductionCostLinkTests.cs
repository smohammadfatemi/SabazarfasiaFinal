using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MaintenanceProductionCostLinkTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context()
        => new(new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options, new Scope(71));

    [Fact]
    public void MaintenanceWorkOrder_ProductionOrderLink_IsCompanyScopedAndRestrictDelete()
    {
        using var db = Context();
        var entity = db.Model.FindEntityType(typeof(MaintenanceWorkOrder))!;
        var fk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(ProductionOrder));
        Assert.Equal(new[] { nameof(MaintenanceWorkOrder.CompanyId), nameof(MaintenanceWorkOrder.ProductionOrderId) },
            fk.Properties.Select(x => x.Name));
        Assert.Equal(new[] { nameof(ProductionOrder.CompanyId), nameof(ProductionOrder.Id) },
            fk.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void ProductionCostEntry_HasUniqueSourceLinksForMaintenanceLaborAndDowntime()
    {
        using var db = Context();
        var entity = db.Model.FindEntityType(typeof(ProductionCostEntry))!;
        var laborIndex = entity.GetIndexes().Single(x => x.IsUnique &&
            x.Properties.Any(p => p.Name == nameof(ProductionCostEntry.SourceMaintenanceLaborEntryId)));
        var downtimeIndex = entity.GetIndexes().Single(x => x.IsUnique &&
            x.Properties.Any(p => p.Name == nameof(ProductionCostEntry.SourceMaintenanceDowntimeEventId)));
        Assert.Equal(new[] { nameof(ProductionCostEntry.CompanyId), nameof(ProductionCostEntry.SourceMaintenanceLaborEntryId) },
            laborIndex.Properties.Select(x => x.Name));
        Assert.Equal(new[] { nameof(ProductionCostEntry.CompanyId), nameof(ProductionCostEntry.SourceMaintenanceDowntimeEventId) },
            downtimeIndex.Properties.Select(x => x.Name));
        Assert.Contains("IS NOT NULL", laborIndex.GetFilter());
        Assert.Contains("IS NOT NULL", downtimeIndex.GetFilter());
    }

    [Fact]
    public void ProductionCostEntry_MaintenanceSourcesUseCompositeTenantForeignKeys()
    {
        using var db = Context();
        var entity = db.Model.FindEntityType(typeof(ProductionCostEntry))!;
        var laborFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(MaintenanceWorkOrderLaborEntry));
        var downtimeFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(MaintenanceDowntimeEvent));
        Assert.Equal(new[] { nameof(ProductionCostEntry.CompanyId), nameof(ProductionCostEntry.SourceMaintenanceLaborEntryId) },
            laborFk.Properties.Select(x => x.Name));
        Assert.Equal(new[] { nameof(ProductionCostEntry.CompanyId), nameof(ProductionCostEntry.SourceMaintenanceDowntimeEventId) },
            downtimeFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, laborFk.DeleteBehavior);
        Assert.Equal(DeleteBehavior.Restrict, downtimeFk.DeleteBehavior);
    }
}
