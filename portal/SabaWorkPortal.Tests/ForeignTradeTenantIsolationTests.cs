using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ForeignTradeTenantIsolationTests
{
    private sealed class CompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId => companyId;
    }

    [Fact]
    public async Task ExportOrdersCustomsAndShipments_AreCompanyScopedAndOwnCompanyId()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using (var companyA = new PortalDbContext(options, new CompanyScope(101)))
        {
            companyA.ForeignExportOrders.Add(new ForeignExportOrder
            {
                CompanyId = 202, Id = 1, SalesOrderId = 101, ExportContractNumber = "EXP-A",
                DestinationCountry = "AE", IncotermsCode = "FOB", CreatedByUserId = "a"
            });
            companyA.ForeignCustomsDeclarations.Add(new ForeignCustomsDeclaration
            {
                CompanyId = 202, Id = 11, ForeignExportOrderId = 1, DeclarationNumber = "CUS-A",
                HsCode = "123456", DeclaredValue = 1000m, DeclaredValueCurrencyCode = "USD",
                NetWeightKg = 10m, GrossWeightKg = 12m, PackageCount = 2, CreatedByUserId = "a"
            });
            companyA.ForeignExportShipments.Add(new ForeignExportShipment
            {
                CompanyId = 202, Id = 111, SalesOrderId = 101, ForeignExportOrderId = 1,
                ForeignCustomsDeclarationId = 11, ShipmentNumber = "SHP-A",
                FreightCurrencyCode = "USD", InsuranceCurrencyCode = "USD", CreatedByUserId = "a"
            });
            companyA.ForeignExportShipmentStatusEvents.Add(new ForeignExportShipmentStatusEvent
            {
                CompanyId = 202, Id = 1111, ShipmentId = 111,
                FromStatus = ForeignExportShipmentStatus.Booked,
                ToStatus = ForeignExportShipmentStatus.InTransit,
                Note = "A shipment departed", ChangedByUserId = "a"
            });
            await companyA.SaveChangesAsync();
        }

        await using (var companyB = new PortalDbContext(options, new CompanyScope(202)))
        {
            companyB.ForeignExportOrders.Add(new ForeignExportOrder
            {
                CompanyId = 202, Id = 2, SalesOrderId = 202, ExportContractNumber = "EXP-B",
                DestinationCountry = "TR", IncotermsCode = "CIF", CreatedByUserId = "b"
            });
            companyB.ForeignCustomsDeclarations.Add(new ForeignCustomsDeclaration
            {
                CompanyId = 202, Id = 22, ForeignExportOrderId = 2, DeclarationNumber = "CUS-B",
                HsCode = "654321", DeclaredValue = 2000m, DeclaredValueCurrencyCode = "EUR",
                NetWeightKg = 20m, GrossWeightKg = 24m, PackageCount = 4, CreatedByUserId = "b"
            });
            companyB.ForeignExportShipments.Add(new ForeignExportShipment
            {
                CompanyId = 202, Id = 222, SalesOrderId = 202, ForeignExportOrderId = 2,
                ForeignCustomsDeclarationId = 22, ShipmentNumber = "SHP-B",
                FreightCurrencyCode = "EUR", InsuranceCurrencyCode = "EUR", CreatedByUserId = "b"
            });
            await companyB.SaveChangesAsync();
        }

        await using (var companyARead = new PortalDbContext(options, new CompanyScope(101)))
        {
            var order = await companyARead.ForeignExportOrders.SingleAsync();
            var customs = await companyARead.ForeignCustomsDeclarations.SingleAsync();
            var shipment = await companyARead.ForeignExportShipments.SingleAsync();
            var statusEvent = await companyARead.ForeignExportShipmentStatusEvents.SingleAsync();

            Assert.Equal(101, order.CompanyId);
            Assert.Equal("EXP-A", order.ExportContractNumber);
            Assert.Equal(101, customs.CompanyId);
            Assert.Equal("CUS-A", customs.DeclarationNumber);
            Assert.Equal(101, shipment.CompanyId);
            Assert.Equal("SHP-A", shipment.ShipmentNumber);
            Assert.Equal(101, statusEvent.CompanyId);

            statusEvent.Note = "tampered";
            await Assert.ThrowsAsync<InvalidOperationException>(() => companyARead.SaveChangesAsync());
        }

        await using (var companyBRead = new PortalDbContext(options, new CompanyScope(202)))
        {
            Assert.Equal("EXP-B", (await companyBRead.ForeignExportOrders.SingleAsync()).ExportContractNumber);
            Assert.Equal("CUS-B", (await companyBRead.ForeignCustomsDeclarations.SingleAsync()).DeclarationNumber);
            Assert.Equal("SHP-B", (await companyBRead.ForeignExportShipments.SingleAsync()).ShipmentNumber);
            Assert.Empty(await companyBRead.ForeignExportShipmentStatusEvents.ToListAsync());
        }

        await using (var noCompany = new PortalDbContext(options, new CompanyScope(null)))
        {
            Assert.Empty(await noCompany.ForeignExportOrders.ToListAsync());
            Assert.Empty(await noCompany.ForeignCustomsDeclarations.ToListAsync());
            Assert.Empty(await noCompany.ForeignExportShipments.ToListAsync());
            Assert.Empty(await noCompany.ForeignExportShipmentStatusEvents.ToListAsync());
        }
    }
}
