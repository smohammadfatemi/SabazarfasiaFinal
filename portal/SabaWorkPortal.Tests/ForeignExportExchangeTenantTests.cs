using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ForeignExportExchangeTenantTests
{
    private sealed class CompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId => companyId;
    }

    [Fact]
    public async Task ExchangeCommitments_AreIsolatedByActiveCompany()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using (var seed = new PortalDbContext(options, new CompanyScope(null)))
        {
            seed.ForeignExportExchangeCommitments.AddRange(
                new ForeignExportExchangeCommitment
                {
                    CompanyId = 101, ForeignExportOrderId = 1, CommitmentNumber = "FX-A",
                    CurrencyCode = "USD", RequiredAmount = 1000m, Status = ForeignExportExchangeCommitmentStatus.Active,
                    CreatedByUserId = "admin-a"
                },
                new ForeignExportExchangeCommitment
                {
                    CompanyId = 202, ForeignExportOrderId = 2, CommitmentNumber = "FX-B",
                    CurrencyCode = "EUR", RequiredAmount = 2000m, Status = ForeignExportExchangeCommitmentStatus.Active,
                    CreatedByUserId = "admin-b"
                });
            await seed.SaveChangesAsync();
        }

        await using (var companyA = new PortalDbContext(options, new CompanyScope(101)))
        {
            var rows = await companyA.ForeignExportExchangeCommitments.ToListAsync();
            Assert.Single(rows);
            Assert.Equal("FX-A", rows[0].CommitmentNumber);
        }

        await using (var companyB = new PortalDbContext(options, new CompanyScope(202)))
        {
            var rows = await companyB.ForeignExportExchangeCommitments.ToListAsync();
            Assert.Single(rows);
            Assert.Equal("FX-B", rows[0].CommitmentNumber);
        }

        await using (var noCompany = new PortalDbContext(options, new CompanyScope(null)))
        {
            Assert.Empty(await noCompany.ForeignExportExchangeCommitments.ToListAsync());
        }
    }

    [Fact]
    public async Task ExchangeAllocations_AreTenantScopedAndAppendOnly()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using (var seed = new PortalDbContext(options, new CompanyScope(null)))
        {
            seed.ForeignExportExchangeAllocations.AddRange(
                new ForeignExportExchangeAllocation
                {
                    CompanyId = 101, CommitmentId = 1, ReceiptDocumentId = 11, ExchangeRateId = 21,
                    AllocatedAmount = 100m, BankFeeAmount = 2m, RateToBaseSnapshot = 42000m,
                    BaseAmountSnapshot = 4200000m, CreatedByUserId = "admin-a"
                },
                new ForeignExportExchangeAllocation
                {
                    CompanyId = 202, CommitmentId = 2, ReceiptDocumentId = 22, ExchangeRateId = 22,
                    AllocatedAmount = 200m, BankFeeAmount = 3m, RateToBaseSnapshot = 45000m,
                    BaseAmountSnapshot = 9000000m, CreatedByUserId = "admin-b"
                });
            await seed.SaveChangesAsync();
        }

        await using (var companyA = new PortalDbContext(options, new CompanyScope(101)))
        {
            var allocation = await companyA.ForeignExportExchangeAllocations.SingleAsync();
            Assert.Equal(101, allocation.CompanyId);
            allocation.Notes = "unauthorized edit";
            await Assert.ThrowsAsync<InvalidOperationException>(() => companyA.SaveChangesAsync());
        }

        await using (var companyB = new PortalDbContext(options, new CompanyScope(202)))
        {
            var rows = await companyB.ForeignExportExchangeAllocations.ToListAsync();
            Assert.Single(rows);
            Assert.Equal(200m, rows[0].AllocatedAmount);
        }
    }

    [Fact]
    public async Task TenantCannotCreateCommitmentForAnotherCompany()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var companyA = new PortalDbContext(options, new CompanyScope(101));
        companyA.ForeignExportExchangeCommitments.Add(new ForeignExportExchangeCommitment
        {
            CompanyId = 202, ForeignExportOrderId = 2, CommitmentNumber = "CROSS-TENANT",
            CurrencyCode = "USD", RequiredAmount = 50m, CreatedByUserId = "user-a"
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => companyA.SaveChangesAsync());
    }
}
