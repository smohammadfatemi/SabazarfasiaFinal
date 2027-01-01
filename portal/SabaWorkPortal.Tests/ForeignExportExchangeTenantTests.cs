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

        await using (var companyASeed = new PortalDbContext(options, new CompanyScope(101)))
        {
            companyASeed.ForeignExportExchangeCommitments.Add(new ForeignExportExchangeCommitment
            {
                CompanyId = 101, ForeignExportOrderId = 1, CommitmentNumber = "FX-A",
                CurrencyCode = "USD", RequiredAmount = 1000m, Status = ForeignExportExchangeCommitmentStatus.Active,
                CreatedByUserId = "admin-a"
            });
            await companyASeed.SaveChangesAsync();
        }

        await using (var companyBSeed = new PortalDbContext(options, new CompanyScope(202)))
        {
            companyBSeed.ForeignExportExchangeCommitments.Add(new ForeignExportExchangeCommitment
            {
                CompanyId = 202, ForeignExportOrderId = 2, CommitmentNumber = "FX-B",
                CurrencyCode = "EUR", RequiredAmount = 2000m, Status = ForeignExportExchangeCommitmentStatus.Active,
                CreatedByUserId = "admin-b"
            });
            await companyBSeed.SaveChangesAsync();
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

        await using (var companyASeed = new PortalDbContext(options, new CompanyScope(101)))
        {
            companyASeed.ForeignExportExchangeAllocations.Add(new ForeignExportExchangeAllocation
            {
                CompanyId = 101, CommitmentId = 1, ReceiptDocumentId = 11, ExchangeRateId = 21,
                AllocatedAmount = 100m, BankFeeAmount = 2m, RateToBaseSnapshot = 42000m,
                BaseAmountSnapshot = 4200000m, CreatedByUserId = "admin-a"
            });
            await companyASeed.SaveChangesAsync();
        }

        await using (var companyBSeed = new PortalDbContext(options, new CompanyScope(202)))
        {
            companyBSeed.ForeignExportExchangeAllocations.Add(new ForeignExportExchangeAllocation
            {
                CompanyId = 202, CommitmentId = 2, ReceiptDocumentId = 22, ExchangeRateId = 22,
                AllocatedAmount = 200m, BankFeeAmount = 3m, RateToBaseSnapshot = 45000m,
                BaseAmountSnapshot = 9000000m, CreatedByUserId = "admin-b"
            });
            await companyBSeed.SaveChangesAsync();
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
    public async Task TenantWriteBoundary_OverridesForgedCompanyIdOnNewCommitment()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using (var companyA = new PortalDbContext(options, new CompanyScope(101)))
        {
            companyA.ForeignExportExchangeCommitments.Add(new ForeignExportExchangeCommitment
            {
                CompanyId = 202, ForeignExportOrderId = 1, CommitmentNumber = "FORGED",
                CurrencyCode = "USD", RequiredAmount = 50m, CreatedByUserId = "user-a"
            });
            await companyA.SaveChangesAsync();
        }

        await using (var companyARead = new PortalDbContext(options, new CompanyScope(101)))
        {
            var row = await companyARead.ForeignExportExchangeCommitments.SingleAsync();
            Assert.Equal(101, row.CompanyId);
            Assert.Equal("FORGED", row.CommitmentNumber);
        }

        await using (var companyBRead = new PortalDbContext(options, new CompanyScope(202)))
        {
            Assert.Empty(await companyBRead.ForeignExportExchangeCommitments.ToListAsync());
        }
    }
    [Fact]
    public async Task ExchangeAllocationReversals_AreTenantScopedAndAppendOnly()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using (var companyASeed = new PortalDbContext(options, new CompanyScope(101)))
        {
            companyASeed.ForeignExportExchangeAllocationReversals.Add(new ForeignExportExchangeAllocationReversal
            {
                CompanyId = 101, AllocationId = 11, ReversedAmount = 25m,
                Reason = "اصلاح مغایرت حواله", CreatedByUserId = "admin-a"
            });
            await companyASeed.SaveChangesAsync();
        }

        await using (var companyBSeed = new PortalDbContext(options, new CompanyScope(202)))
        {
            companyBSeed.ForeignExportExchangeAllocationReversals.Add(new ForeignExportExchangeAllocationReversal
            {
                CompanyId = 202, AllocationId = 22, ReversedAmount = 10m,
                Reason = "اصلاح سند دریافت", CreatedByUserId = "admin-b"
            });
            await companyBSeed.SaveChangesAsync();
        }

        await using (var companyA = new PortalDbContext(options, new CompanyScope(101)))
        {
            var reversal = await companyA.ForeignExportExchangeAllocationReversals.SingleAsync();
            Assert.Equal(101, reversal.CompanyId);
            Assert.Equal(25m, reversal.ReversedAmount);
            reversal.Reason = "تغییر غیرمجاز سابقه";
            await Assert.ThrowsAsync<InvalidOperationException>(() => companyA.SaveChangesAsync());
        }

        await using (var companyB = new PortalDbContext(options, new CompanyScope(202)))
        {
            var rows = await companyB.ForeignExportExchangeAllocationReversals.ToListAsync();
            Assert.Single(rows);
            Assert.Equal(10m, rows[0].ReversedAmount);
            Assert.Equal("اصلاح سند دریافت", rows[0].Reason);
        }
    }

    [Fact]
    public async Task TenantWriteBoundary_OverridesForgedCompanyIdOnNewExchangeReversal()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using (var companyA = new PortalDbContext(options, new CompanyScope(101)))
        {
            companyA.ForeignExportExchangeAllocationReversals.Add(new ForeignExportExchangeAllocationReversal
            {
                CompanyId = 202, AllocationId = 77, ReversedAmount = 5m,
                Reason = "ثبت آزمایشی کنترل شرکت", CreatedByUserId = "user-a"
            });
            await companyA.SaveChangesAsync();
        }

        await using (var companyARead = new PortalDbContext(options, new CompanyScope(101)))
        {
            var reversal = await companyARead.ForeignExportExchangeAllocationReversals.SingleAsync();
            Assert.Equal(101, reversal.CompanyId);
            Assert.Equal(5m, reversal.ReversedAmount);
        }

        await using (var companyBRead = new PortalDbContext(options, new CompanyScope(202)))
        {
            Assert.Empty(await companyBRead.ForeignExportExchangeAllocationReversals.ToListAsync());
        }
    }

}
