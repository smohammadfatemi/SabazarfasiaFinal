using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CorrespondenceRegisterTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    [Fact]
    public async Task CorrespondenceRecords_AreVisibleOnlyInsideActiveCompany()
    {
        var databaseName = Guid.NewGuid().ToString();
        await using (var companyOne = CreateContext(1, databaseName))
        {
            companyOne.CorrespondenceRecords.Add(new CorrespondenceRecord { ReferenceNumber = "IN-001", Subject = "Company one" });
            await companyOne.SaveChangesAsync();
        }
        await using (var companyTwo = CreateContext(2, databaseName))
        {
            companyTwo.CorrespondenceRecords.Add(new CorrespondenceRecord { ReferenceNumber = "IN-002", Subject = "Company two" });
            await companyTwo.SaveChangesAsync();
        }
        await using var db = CreateContext(1, databaseName);
        var visible = await db.CorrespondenceRecords.Select(x => x.ReferenceNumber).ToListAsync();
        Assert.Equal(new[] { "IN-001" }, visible);
    }

    [Fact]
    public async Task CorrespondenceInsert_UsesValidatedActiveCompany()
    {
        await using var db = CreateContext(7);
        var record = new CorrespondenceRecord
        {
            CompanyId = 999,
            ReferenceNumber = "OUT-007",
            Subject = "Tenant stamping"
        };
        db.CorrespondenceRecords.Add(record);
        await db.SaveChangesAsync();
        Assert.Equal(7, record.CompanyId);
    }

    [Fact]
    public async Task CorrespondenceInsert_IsBlockedWithoutActiveCompany()
    {
        await using var db = CreateContext(null);
        db.CorrespondenceRecords.Add(new CorrespondenceRecord
        {
            ReferenceNumber = "IN-NULL",
            Subject = "Must not be persisted"
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    private static PortalDbContext CreateContext(int? companyId, string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }
}
