using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CompanyIntegrationConnectionTenantTests
{
    private sealed class CompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId => companyId;
    }

    [Fact]
    public async Task ConnectorQueries_AreIsolatedByActiveCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        await using (var seed = new PortalDbContext(options, new CompanyScope(null)))
        {
            seed.Companies.AddRange(
                new Company { Id = 101, Name = "Company A", Code = "A" },
                new Company { Id = 202, Name = "Company B", Code = "B" });

            seed.CompanyIntegrationConnections.AddRange(
                new CompanyIntegrationConnection
                {
                    CompanyId = 101,
                    Name = "AD A",
                    Host = "192.168.10.20",
                    Port = 636,
                    UseTls = true,
                    CreatedByUserId = "admin-a"
                },
                new CompanyIntegrationConnection
                {
                    CompanyId = 202,
                    Name = "AD B",
                    Host = "192.168.20.20",
                    Port = 636,
                    UseTls = true,
                    CreatedByUserId = "admin-b"
                });

            await seed.SaveChangesAsync();
        }

        await using (var companyA = new PortalDbContext(options, new CompanyScope(101)))
        {
            var rows = await companyA.CompanyIntegrationConnections.ToListAsync();
            Assert.Single(rows);
            Assert.Equal(101, rows[0].CompanyId);
            Assert.Equal("AD A", rows[0].Name);
        }

        await using (var companyB = new PortalDbContext(options, new CompanyScope(202)))
        {
            var rows = await companyB.CompanyIntegrationConnections.ToListAsync();
            Assert.Single(rows);
            Assert.Equal(202, rows[0].CompanyId);
            Assert.Equal("AD B", rows[0].Name);
        }

        await using (var noCompany = new PortalDbContext(options, new CompanyScope(null)))
        {
            Assert.Empty(await noCompany.CompanyIntegrationConnections.ToListAsync());
        }
    }
}