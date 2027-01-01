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
            companyA.ForeignCustomsDeclarationLines.Add(new ForeignCustomsDeclarationLine
            {
                CompanyId = 202, Id = 1112, ForeignCustomsDeclarationId = 11, LineNumber = 1,
                HsCode = "123456", GoodsDescription = "Test export goods", CountryOfOrigin = "IR",
                Quantity = 10m, PackageCount = 2, Unit = "PCS", NetWeightKg = 10m,
                GrossWeightKg = 12m, DeclaredValue = 1000m, CurrencyCode = "USD"
            });
            companyA.ForeignTradeDocuments.Add(new ForeignTradeDocument
            {
                CompanyId = 202, Id = 1113, RelatedEntityType = "Customs", RelatedEntityId = 11,
                DocumentCategory = "CustomsDeclaration", Title = "Customs A",
                OriginalFileName = "customs-a.pdf", FileExtension = ".pdf",
                ContentType = "application/pdf", StoredFileName = "a1113.pdf",
                Sha256 = new string('A', 64), FileSize = 128, UploadedByUserId = "a"
            });
            companyA.ForeignExportCosts.Add(new ForeignExportCost
            {
                CompanyId = 202, Id = 1114, ForeignExportOrderId = 10, Category = ForeignExportCostCategory.CustomsDuty,
                Description = "Customs duty A", ExpenseDate = new DateOnly(2026, 12, 31),
                Amount = 100m, CurrencyCode = "USD", RateToBaseSnapshot = 40m,
                BaseAmountSnapshot = 4000m, Status = ForeignExportCostStatus.Approved,
                CreatedByUserId = "a"
            });            companyA.ForeignExportShipments.Add(new ForeignExportShipment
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
            companyB.ForeignCustomsDeclarationLines.Add(new ForeignCustomsDeclarationLine
            {
                CompanyId = 101, Id = 2222, ForeignCustomsDeclarationId = 22, LineNumber = 1,
                HsCode = "654321", GoodsDescription = "Tenant B goods", CountryOfOrigin = "TR",
                Quantity = 20m, PackageCount = 4, Unit = "PCS", NetWeightKg = 20m,
                GrossWeightKg = 24m, DeclaredValue = 2000m, CurrencyCode = "EUR"
            });
            companyB.ForeignTradeDocuments.Add(new ForeignTradeDocument
            {
                CompanyId = 101, Id = 2223, RelatedEntityType = "Customs", RelatedEntityId = 22,
                DocumentCategory = "CustomsDeclaration", Title = "Customs B",
                OriginalFileName = "customs-b.pdf", FileExtension = ".pdf",
                ContentType = "application/pdf", StoredFileName = "b2223.pdf",
                Sha256 = new string('B', 64), FileSize = 256, UploadedByUserId = "b"
            });
            companyB.ForeignExportCosts.Add(new ForeignExportCost
            {
                CompanyId = 101, Id = 2224, ForeignExportOrderId = 20, Category = ForeignExportCostCategory.Clearance,
                Description = "Clearance cost B", ExpenseDate = new DateOnly(2026, 12, 31),
                Amount = 200m, CurrencyCode = "EUR", RateToBaseSnapshot = 50m,
                BaseAmountSnapshot = 10000m, Status = ForeignExportCostStatus.Draft,
                CreatedByUserId = "b"
            });            companyB.ForeignExportShipments.Add(new ForeignExportShipment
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
            var customsLine = await companyARead.ForeignCustomsDeclarationLines.SingleAsync();
            var document = await companyARead.ForeignTradeDocuments.SingleAsync();
            var exportCost = await companyARead.ForeignExportCosts.SingleAsync();

            Assert.Equal(101, order.CompanyId);
            Assert.Equal("EXP-A", order.ExportContractNumber);
            Assert.Equal(101, customs.CompanyId);
            Assert.Equal("CUS-A", customs.DeclarationNumber);
            Assert.Equal(101, shipment.CompanyId);
            Assert.Equal("SHP-A", shipment.ShipmentNumber);
            Assert.Equal(101, statusEvent.CompanyId);
            Assert.Equal(101, customsLine.CompanyId);
            Assert.Equal(2, customsLine.PackageCount);
            Assert.Equal(101, document.CompanyId);
            Assert.Equal("Customs A", document.Title);
            Assert.Equal(101, exportCost.CompanyId);
            Assert.Equal("Customs duty A", exportCost.Description);

            statusEvent.Note = "tampered";
            await Assert.ThrowsAsync<InvalidOperationException>(() => companyARead.SaveChangesAsync());
        }

        await using (var companyBRead = new PortalDbContext(options, new CompanyScope(202)))
        {
            Assert.Equal("EXP-B", (await companyBRead.ForeignExportOrders.SingleAsync()).ExportContractNumber);
            Assert.Equal("CUS-B", (await companyBRead.ForeignCustomsDeclarations.SingleAsync()).DeclarationNumber);
            Assert.Equal("SHP-B", (await companyBRead.ForeignExportShipments.SingleAsync()).ShipmentNumber);
            Assert.Empty(await companyBRead.ForeignExportShipmentStatusEvents.ToListAsync());
            Assert.Equal("Tenant B goods", (await companyBRead.ForeignCustomsDeclarationLines.SingleAsync()).GoodsDescription);
            Assert.Equal("Customs B", (await companyBRead.ForeignTradeDocuments.SingleAsync()).Title);
            Assert.Equal("Clearance cost B", (await companyBRead.ForeignExportCosts.SingleAsync()).Description);
        }

        await using (var crossTenantDocumentWrite = new PortalDbContext(options, new CompanyScope(202)))
        {
            var foreignDocument = new ForeignTradeDocument
            {
                CompanyId = 101, Id = 1113, RelatedEntityType = "Customs", RelatedEntityId = 11,
                DocumentCategory = "CustomsDeclaration", Title = "Cross-tenant edit",
                OriginalFileName = "customs-a.pdf", FileExtension = ".pdf",
                ContentType = "application/pdf", StoredFileName = "a1113.pdf",
                Sha256 = new string('A', 64), FileSize = 128, UploadedByUserId = "a"
            };
            crossTenantDocumentWrite.Attach(foreignDocument);
            crossTenantDocumentWrite.Entry(foreignDocument).Property(x => x.Title).IsModified = true;
            await Assert.ThrowsAsync<InvalidOperationException>(() => crossTenantDocumentWrite.SaveChangesAsync());
        }

        await using (var crossTenantLineWrite = new PortalDbContext(options, new CompanyScope(202)))
        {
            var foreignLine = new ForeignCustomsDeclarationLine
            {
                CompanyId = 101, Id = 1112, ForeignCustomsDeclarationId = 11, LineNumber = 1,
                HsCode = "123456", GoodsDescription = "Foreign line", CountryOfOrigin = "IR",
                Quantity = 10m, PackageCount = 2, Unit = "PCS", NetWeightKg = 10m,
                GrossWeightKg = 12m, DeclaredValue = 1000m, CurrencyCode = "USD"
            };
            crossTenantLineWrite.Attach(foreignLine);
            crossTenantLineWrite.Entry(foreignLine).Property(x => x.Notes).IsModified = true;
            await Assert.ThrowsAsync<InvalidOperationException>(() => crossTenantLineWrite.SaveChangesAsync());
        }

        await using (var crossTenantCostWrite = new PortalDbContext(options, new CompanyScope(202)))
        {
            var foreignCost = new ForeignExportCost
            {
                CompanyId = 101, Id = 1114, ForeignExportOrderId = 10, Category = ForeignExportCostCategory.CustomsDuty,
                Description = "Cross-tenant cost edit", ExpenseDate = new DateOnly(2026, 12, 31),
                Amount = 100m, CurrencyCode = "USD", RateToBaseSnapshot = 40m,
                BaseAmountSnapshot = 4000m, Status = ForeignExportCostStatus.Approved,
                CreatedByUserId = "a"
            };
            crossTenantCostWrite.Attach(foreignCost);
            crossTenantCostWrite.Entry(foreignCost).Property(x => x.Description).IsModified = true;
            await Assert.ThrowsAsync<InvalidOperationException>(() => crossTenantCostWrite.SaveChangesAsync());
        }
        await using (var noCompany = new PortalDbContext(options, new CompanyScope(null)))
        {
            Assert.Empty(await noCompany.ForeignExportOrders.ToListAsync());
            Assert.Empty(await noCompany.ForeignCustomsDeclarations.ToListAsync());
            Assert.Empty(await noCompany.ForeignExportShipments.ToListAsync());
            Assert.Empty(await noCompany.ForeignExportShipmentStatusEvents.ToListAsync());
            Assert.Empty(await noCompany.ForeignCustomsDeclarationLines.ToListAsync());
            Assert.Empty(await noCompany.ForeignTradeDocuments.ToListAsync());
            Assert.Empty(await noCompany.ForeignExportCosts.ToListAsync());
            noCompany.ForeignTradeDocuments.Add(new ForeignTradeDocument
            {
                RelatedEntityType = "Customs", RelatedEntityId = 1, DocumentCategory = "Other",
                Title = "No tenant", OriginalFileName = "x.pdf", FileExtension = ".pdf",
                ContentType = "application/pdf", StoredFileName = "x.pdf", Sha256 = new string('A', 64),
                FileSize = 1, UploadedByUserId = "none"
            });
            await Assert.ThrowsAsync<InvalidOperationException>(() => noCompany.SaveChangesAsync());
            noCompany.ChangeTracker.Clear();
            noCompany.ForeignExportCosts.Add(new ForeignExportCost { ForeignExportOrderId = 1, Category = ForeignExportCostCategory.OtherDirect, Description = "No company", ExpenseDate = new DateOnly(2026, 12, 31), Amount = 1m, CurrencyCode = "IRR", RateToBaseSnapshot = 1m, BaseAmountSnapshot = 1m, CreatedByUserId = "none" });
            await Assert.ThrowsAsync<InvalidOperationException>(() => noCompany.SaveChangesAsync());
        }
    }
}
