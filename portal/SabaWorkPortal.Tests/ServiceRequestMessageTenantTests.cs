using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ServiceRequestMessageTenantTests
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

    [Fact]
    public async Task MessageQueryFilter_IsolatesCompanies()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenantOne = CreateContext(database, 1))
        {
            var ticket = new ServiceRequest { TicketCode = "T-1", RequesterId = "requester-1" };
            tenantOne.ServiceRequests.Add(ticket);
            await tenantOne.SaveChangesAsync();
            tenantOne.ServiceRequestMessages.Add(new ServiceRequestMessage
            {
                ServiceRequestId = ticket.Id,
                AuthorUserId = "requester-1",
                Body = "Public update"
            });
            await tenantOne.SaveChangesAsync();
        }

        await using (var tenantTwo = CreateContext(database, 2))
        {
            var ticket = new ServiceRequest { TicketCode = "T-2", RequesterId = "requester-2" };
            tenantTwo.ServiceRequests.Add(ticket);
            await tenantTwo.SaveChangesAsync();
            tenantTwo.ServiceRequestMessages.Add(new ServiceRequestMessage
            {
                ServiceRequestId = ticket.Id,
                AuthorUserId = "requester-2",
                Body = "Another company's update"
            });
            await tenantTwo.SaveChangesAsync();
        }

        await using var selected = CreateContext(database, 1);
        var messages = await selected.ServiceRequestMessages.AsNoTracking().ToListAsync();

        Assert.Single(messages);
        Assert.Equal("Public update", messages[0].Body);
        Assert.Equal(1, messages[0].CompanyId);
    }

    [Fact]
    public async Task RequesterConversationQuery_ExcludesInternalNotes()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var db = CreateContext(database, 4))
        {
            var ticket = new ServiceRequest { TicketCode = "T-4", RequesterId = "requester-4" };
            db.ServiceRequests.Add(ticket);
            await db.SaveChangesAsync();
            db.ServiceRequestMessages.AddRange(
                new ServiceRequestMessage
                {
                    ServiceRequestId = ticket.Id,
                    AuthorUserId = "requester-4",
                    Body = "Requester-visible reply",
                    IsInternal = false
                },
                new ServiceRequestMessage
                {
                    ServiceRequestId = ticket.Id,
                    AuthorUserId = "technician-4",
                    Body = "Private technician note",
                    IsInternal = true
                });
            await db.SaveChangesAsync();
        }

        await using var requester = CreateContext(database, 4);
        var visible = await requester.ServiceRequestMessages.AsNoTracking()
            .Where(x => x.ServiceRequestId == 1 && !x.IsInternal)
            .Select(x => x.Body)
            .ToListAsync();

        Assert.Single(visible);
        Assert.Equal("Requester-visible reply", visible[0]);
    }

    [Fact]
    public async Task MessageWrite_IsStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var ticket = new ServiceRequest { TicketCode = "T-7", RequesterId = "requester" };
        db.ServiceRequests.Add(ticket);
        await db.SaveChangesAsync();

        var message = new ServiceRequestMessage
        {
            CompanyId = 999,
            ServiceRequestId = ticket.Id,
            AuthorUserId = "requester",
            Body = "Tenant-safe message"
        };
        db.ServiceRequestMessages.Add(message);
        await db.SaveChangesAsync();

        Assert.Equal(7, message.CompanyId);
    }

    [Fact]
    public void MessageUpdate_FromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new ServiceRequestMessage
        {
            Id = 12,
            CompanyId = 9,
            ServiceRequestId = 2,
            AuthorUserId = "foreign-user",
            Body = "Foreign message"
        };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Body).CurrentValue = "Tampered";
        db.Entry(foreign).Property(x => x.Body).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesAndBlocksMessageWrites()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 3))
        {
            var ticket = new ServiceRequest { TicketCode = "T-3", RequesterId = "requester" };
            tenant.ServiceRequests.Add(ticket);
            await tenant.SaveChangesAsync();
            tenant.ServiceRequestMessages.Add(new ServiceRequestMessage
            {
                ServiceRequestId = ticket.Id,
                AuthorUserId = "requester",
                Body = "Tenant three"
            });
            await tenant.SaveChangesAsync();
        }

        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.ServiceRequestMessages.AsNoTracking().ToListAsync());
        noTenant.ServiceRequestMessages.Add(new ServiceRequestMessage
        {
            ServiceRequestId = 1,
            AuthorUserId = "requester",
            Body = "No tenant"
        });
        Assert.Throws<InvalidOperationException>(() => noTenant.SaveChanges());
    }
}
