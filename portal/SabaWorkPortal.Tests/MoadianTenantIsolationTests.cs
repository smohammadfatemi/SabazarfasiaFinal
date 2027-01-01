using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MoadianTenantIsolationTests
{
    private sealed class CompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId => companyId;
    }

    [Fact]
    public async Task MoadianMappingsSubmissionsAndEvents_AreCompanyScoped()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using (var tenantA = new PortalDbContext(options, new CompanyScope(101)))
        {
            var submission = new MoadianInvoiceSubmission
            {
                CompanyId = 202,
                SalesOrderId = 101,
                TaxId = "TAX-A-001",
                Status = "Prepared",
                CreatedByUserId = "tenant-a"
            };
            submission.Events.Add(new MoadianInvoiceEvent
            {
                CompanyId = 202,
                EventType = "Prepared",
                NewStatus = "Prepared",
                Message = "Tenant A event",
                CreatedByUserId = "tenant-a"
            });

            tenantA.MoadianProductMappings.Add(new MoadianProductMapping
            {
                CompanyId = 202,
                ProductCode = "A-ITEM",
                StandardProductServiceId = "1234567890123",
                MeasurementUnitCode = "162",
                VatRatePercent = 10m,
                CreatedByUserId = "tenant-a",
                UpdatedByUserId = "tenant-a"
            });
            tenantA.MoadianInvoiceSubmissions.Add(submission);
            await tenantA.SaveChangesAsync();

            Assert.Equal(101, submission.CompanyId);
            Assert.All(submission.Events, item => Assert.Equal(101, item.CompanyId));
        }

        await using (var tenantB = new PortalDbContext(options, new CompanyScope(202)))
        {
            var submission = new MoadianInvoiceSubmission
            {
                CompanyId = 101,
                SalesOrderId = 202,
                TaxId = "TAX-B-001",
                Status = "Prepared",
                CreatedByUserId = "tenant-b"
            };
            submission.Events.Add(new MoadianInvoiceEvent
            {
                CompanyId = 101,
                EventType = "Prepared",
                NewStatus = "Prepared",
                Message = "Tenant B event",
                CreatedByUserId = "tenant-b"
            });

            tenantB.MoadianProductMappings.Add(new MoadianProductMapping
            {
                CompanyId = 101,
                ProductCode = "B-ITEM",
                StandardProductServiceId = "9876543210987",
                MeasurementUnitCode = "163",
                VatRatePercent = 10m,
                CreatedByUserId = "tenant-b",
                UpdatedByUserId = "tenant-b"
            });
            tenantB.MoadianInvoiceSubmissions.Add(submission);
            await tenantB.SaveChangesAsync();

            Assert.Equal(202, submission.CompanyId);
            Assert.All(submission.Events, item => Assert.Equal(202, item.CompanyId));
        }

        await using (var tenantARead = new PortalDbContext(options, new CompanyScope(101)))
        {
            Assert.Equal("A-ITEM", (await tenantARead.MoadianProductMappings.SingleAsync()).ProductCode);
            var submission = await tenantARead.MoadianInvoiceSubmissions
                .Include(x => x.Events).SingleAsync();
            Assert.Equal("TAX-A-001", submission.TaxId);
            Assert.Equal("Tenant A event", Assert.Single(submission.Events).Message);
        }

        await using (var tenantBRead = new PortalDbContext(options, new CompanyScope(202)))
        {
            Assert.Equal("B-ITEM", (await tenantBRead.MoadianProductMappings.SingleAsync()).ProductCode);
            var submission = await tenantBRead.MoadianInvoiceSubmissions
                .Include(x => x.Events).SingleAsync();
            Assert.Equal("TAX-B-001", submission.TaxId);
            Assert.Equal("Tenant B event", Assert.Single(submission.Events).Message);
        }
    }
}
