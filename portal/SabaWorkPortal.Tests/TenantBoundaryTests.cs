using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class TenantBoundaryTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string databaseName, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    private static async Task SeedRequestAsync(string databaseName, int companyId, string ticketCode)
    {
        await using var db = CreateContext(databaseName, companyId);
        db.ServiceRequests.Add(new ServiceRequest
        {
            TicketCode = ticketCode,
            RequesterId = $"user-{companyId}",
            Subject = $"Company {companyId} request",
            Description = "Tenant boundary test",
            Category = "test"
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task QueryFilter_OnlyReturnsRowsForSelectedCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await SeedRequestAsync(databaseName, 1, "IT-COMPANY-1");
        await SeedRequestAsync(databaseName, 2, "IT-COMPANY-2");

        await using var companyOne = CreateContext(databaseName, 1);
        var visible = await companyOne.ServiceRequests.AsNoTracking().ToListAsync();

        Assert.Single(visible);
        Assert.Equal("IT-COMPANY-1", visible[0].TicketCode);

        await using var companyTwo = CreateContext(databaseName, 2);
        var otherVisible = await companyTwo.ServiceRequests.AsNoTracking().ToListAsync();

        Assert.Single(otherVisible);
        Assert.Equal("IT-COMPANY-2", otherVisible[0].TicketCode);
    }

    [Fact]
    public async Task MissingCompanyScope_HidesTenantRowsAndBlocksWrites()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        await SeedRequestAsync(databaseName, 1, "IT-COMPANY-1");

        await using var noCompany = CreateContext(databaseName, null);
        Assert.Empty(await noCompany.ServiceRequests.AsNoTracking().ToListAsync());

        noCompany.ServiceRequests.Add(new ServiceRequest
        {
            TicketCode = "IT-NO-COMPANY",
            RequesterId = "user-without-company",
            Subject = "Must be rejected",
            Description = "Tenant boundary test"
        });

        Assert.Throws<InvalidOperationException>(() => noCompany.SaveChanges(acceptAllChangesOnSuccess: false));
    }

    [Fact]
    public void UpdateOfAnotherCompaniesRow_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 2);
        var foreignTicket = new ServiceRequest
        {
            Id = 42,
            CompanyId = 1,
            TicketCode = "IT-FOREIGN",
            RequesterId = "user-1",
            Subject = "Original",
            Description = "Tenant boundary test"
        };

        db.Attach(foreignTicket);
        db.Entry(foreignTicket).Property(x => x.Subject).CurrentValue = "Tampered";
        db.Entry(foreignTicket).Property(x => x.Subject).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void DeleteOfAnotherCompaniesRow_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 2);
        var foreignTicket = new ServiceRequest
        {
            Id = 43,
            CompanyId = 1,
            TicketCode = "IT-FOREIGN-DELETE",
            RequesterId = "user-1",
            Subject = "Foreign row",
            Description = "Tenant boundary test"
        };

        db.Attach(foreignTicket);
        db.Remove(foreignTicket);

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task AddedRows_AreStampedWithSelectedCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 2);
        var ticket = new ServiceRequest
        {
            CompanyId = 999,
            TicketCode = "IT-COMPANY-STAMP",
            RequesterId = "user-2",
            Subject = "Company stamp test",
            Description = "Tenant boundary test"
        };

        db.ServiceRequests.Add(ticket);
        await db.SaveChangesAsync();

        Assert.Equal(2, ticket.CompanyId);
    }

    [Fact]
    public async Task AsyncSaveChangesOverload_AlsoEnforcesTenantBoundary()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), null);
        db.ServiceRequests.Add(new ServiceRequest
        {
            TicketCode = "IT-ASYNC-NO-COMPANY",
            RequesterId = "user-without-company",
            Subject = "Must be rejected",
            Description = "Tenant boundary test"
        });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => db.SaveChangesAsync(acceptAllChangesOnSuccess: true, CancellationToken.None));
    }
}
