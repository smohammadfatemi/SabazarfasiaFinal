using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MaintenanceLaborDowntimeTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context(string database, int? companyId)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(database).Options, new Scope(companyId));

    [Fact]
    public async Task LaborAndDowntime_AreStampedAndIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        long workOrderId;
        await using (var tenantA = Context(database, 31))
        {
            var asset = new MaintenanceAsset { AssetCode = "ASSET-31", Name = "Press", CreatedByUserId = "admin" };
            tenantA.MaintenanceAssets.Add(asset);
            await tenantA.SaveChangesAsync();

            var order = new MaintenanceWorkOrder
            {
                WorkOrderNumber = "MWO-31", AssetId = asset.Id, WorkType = MaintenanceStrategy.Corrective,
                Status = MaintenanceWorkOrderStatus.InProgress, ScheduledAtUtc = DateTime.UtcNow,
                ResponsibleUserId = "tech-31", CreatedByUserId = "admin"
            };
            tenantA.MaintenanceWorkOrders.Add(order);
            await tenantA.SaveChangesAsync();
            workOrderId = order.Id;

            tenantA.MaintenanceWorkOrderLaborEntries.Add(new MaintenanceWorkOrderLaborEntry
            {
                CompanyId = 999, WorkOrderId = workOrderId, EmployeeUserId = "tech-31", Activity = "Repair",
                Minutes = 45, RatePerMinuteSnapshot = 1200, CostAmount = 54000, CurrencyCode = "IRR",
                StartedAtUtc = DateTime.UtcNow.AddHours(-2), EndedAtUtc = DateTime.UtcNow.AddHours(-1),
                RecordedByUserId = "admin"
            });
            tenantA.MaintenanceDowntimeEvents.Add(new MaintenanceDowntimeEvent
            {
                CompanyId = 999, WorkOrderId = workOrderId, Reason = "Bearing failure", DowntimeCategory = "Breakdown",
                StartedAtUtc = DateTime.UtcNow.AddHours(-3), EndedAtUtc = DateTime.UtcNow.AddHours(-2),
                DowntimeMinutes = 60, ProductionImpactMinutes = 45, RatePerMinuteSnapshot = 2500,
                CostAmount = 150000, CurrencyCode = "IRR", RecordedByUserId = "admin"
            });
            await tenantA.SaveChangesAsync();
        }

        await using (var tenantB = Context(database, 32))
        {
            Assert.Empty(await tenantB.MaintenanceWorkOrderLaborEntries.ToListAsync());
            Assert.Empty(await tenantB.MaintenanceDowntimeEvents.ToListAsync());
        }

        await using var selected = Context(database, 31);
        var labor = Assert.Single(await selected.MaintenanceWorkOrderLaborEntries.ToListAsync());
        var downtime = Assert.Single(await selected.MaintenanceDowntimeEvents.ToListAsync());
        Assert.Equal(31, labor.CompanyId);
        Assert.Equal(31, downtime.CompanyId);
        Assert.Equal(54000, labor.CostAmount);
        Assert.Equal(150000, downtime.CostAmount);
    }

    [Fact]
    public async Task LaborAndDowntimeWrites_RequireValidatedCompany()
    {
        await using var db = Context(Guid.NewGuid().ToString("N"), null);
        db.MaintenanceWorkOrderLaborEntries.Add(new MaintenanceWorkOrderLaborEntry
        {
            WorkOrderId = 1, EmployeeUserId = "tech", Activity = "Repair", Minutes = 15,
            StartedAtUtc = DateTime.UtcNow.AddMinutes(-20), EndedAtUtc = DateTime.UtcNow.AddMinutes(-5),
            RecordedByUserId = "admin"
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
}
