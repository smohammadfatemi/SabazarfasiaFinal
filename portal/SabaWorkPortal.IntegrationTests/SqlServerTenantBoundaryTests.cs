using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class SqlServerTenantBoundaryTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
        ?? throw new InvalidOperationException("ConnectionStrings__Portal must point to the disposable SQL Server integration database.");

    private static int NewCompanyId() => RandomNumberGenerator.GetInt32(1_000_000, 2_000_000_000);

    private static PortalDbContext CreateContext(int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.EnableRetryOnFailure())
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    private static CrmQuotation CreateQuotation(CrmCustomer customer, string owner)
    {
        var quotation = new CrmQuotation
        {
            Customer = customer,
            CustomerId = customer.Id,
            DocumentNumber = $"IT-{Guid.NewGuid():N}",
            CurrencyCode = "IRR",
            OwnerUserId = owner,
            CreatedByUserId = owner,
            IssueDateUtc = DateTime.UtcNow
        };
        quotation.Lines.Add(new CrmQuotationLine
        {
            LineNumber = 1,
            ProductGroup = "integration",
            ProductNameSnapshot = "Tenant test product",
            Description = "SQL tenant isolation test",
            Unit = "item",
            Quantity = 2m,
            UnitPrice = 12.50m
        });
        quotation.TechnicalSpecifications.Add(new CrmQuotationTechnicalSpecification
        {
            Name = "Power",
            Value = "5",
            Unit = "kW",
            DisplayOrder = 1
        });
        quotation.AuditEvents.Add(new CrmQuotationAuditEvent
        {
            ActorUserId = owner,
            ActionKey = "quotation.created",
            NewStatus = CrmQuotationStatus.Draft,
            RevisionNumber = 1
        });
        CrmQuotationCalculator.Recalculate(quotation);
        return quotation;
    }
    private static async Task CleanupAsync(params int[] companyIds)
    {
        await using var cleanup = CreateContext(null);
        foreach (var companyId in companyIds)
        {
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [VoipCalls] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotationApprovals] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotationAuditEvents] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotationTechnicalSpecifications] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotationLines] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotations] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmPriceRequests] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmActivities] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmCustomers] WHERE [CompanyId] = {companyId};");
        }
    }

    [Fact]
    public async Task SqlServer_QueriesAndWritesAreIsolatedAcrossCrmAndVoipTenants()
    {
        var companyOne = NewCompanyId();
        var companyTwo = NewCompanyId();
        while (companyTwo == companyOne) companyTwo = NewCompanyId();

        try
        {
            int customerOneId;
            int quotationOneId;
            int customerTwoId;
            int quotationTwoId;

            await using (var tenantOne = CreateContext(companyOne))
            {
                var customer = new CrmCustomer
                {
                    CompanyId = -1,
                    Name = $"SQL integration customer {Guid.NewGuid():N}",
                    OwnerUserId = "integration-owner-one"
                };
                tenantOne.CrmCustomers.Add(customer);
                await tenantOne.SaveChangesAsync();
                customerOneId = customer.Id;

                var call = new VoipCall
                {
                    CompanyId = -1,
                    CustomerId = customer.Id,
                    Customer = customer,
                    Provider = "integration-test",
                    ExternalCallId = Guid.NewGuid().ToString("N"),
                    CallerNumber = "02111111111",
                    CallerNumberNormalized = "02111111111",
                    CalledNumber = "02122222222",
                    CalledNumberNormalized = "02122222222",
                    Direction = "inbound",
                    Disposition = "ANSWERED",
                    StartedAtUtc = DateTime.UtcNow
                };
                var priceRequest = new CrmPriceRequest
                {
                    CompanyId = -1,
                    CustomerId = customer.Id,
                    Customer = customer,
                    TrackingCode = $"IT-{Guid.NewGuid():N}",
                    OwnerUserId = "integration-owner-one",
                    CreatedByUserId = "integration-owner-one",
                    Subject = "SQL tenant isolation test",
                    Description = "Tenant-one integration record"
                };

                tenantOne.VoipCalls.Add(call);
                tenantOne.CrmPriceRequests.Add(priceRequest);
                await tenantOne.SaveChangesAsync();

                Assert.Equal(companyOne, customer.CompanyId);
                Assert.Equal(companyOne, call.CompanyId);
                Assert.Equal(companyOne, priceRequest.CompanyId);
                var quotation = CreateQuotation(customer, "integration-owner-one");
                tenantOne.CrmQuotations.Add(quotation);
                await tenantOne.SaveChangesAsync();
                quotationOneId = quotation.Id;
                Assert.Equal(companyOne, quotation.CompanyId);
                Assert.Equal(companyOne, quotation.Lines.Single().CompanyId);
            }

            await using (var tenantTwo = CreateContext(companyTwo))
            {
                var customer = new CrmCustomer
                {
                    CompanyId = -1,
                    Name = $"SQL integration customer {Guid.NewGuid():N}",
                    OwnerUserId = "integration-owner-two"
                };
                tenantTwo.CrmCustomers.Add(customer);
                await tenantTwo.SaveChangesAsync();
                customerTwoId = customer.Id;

                var call = new VoipCall
                {
                    CompanyId = -1,
                    CustomerId = customer.Id,
                    Customer = customer,
                    Provider = "integration-test",
                    ExternalCallId = Guid.NewGuid().ToString("N"),
                    CallerNumber = "03111111111",
                    CallerNumberNormalized = "03111111111",
                    CalledNumber = "03122222222",
                    CalledNumberNormalized = "03122222222",
                    Direction = "inbound",
                    Disposition = "ANSWERED",
                    StartedAtUtc = DateTime.UtcNow
                };
                var priceRequest = new CrmPriceRequest
                {
                    CompanyId = -1,
                    CustomerId = customer.Id,
                    Customer = customer,
                    TrackingCode = $"IT-{Guid.NewGuid():N}",
                    OwnerUserId = "integration-owner-two",
                    CreatedByUserId = "integration-owner-two",
                    Subject = "SQL tenant isolation test",
                    Description = "Tenant-two integration record"
                };

                tenantTwo.VoipCalls.Add(call);
                tenantTwo.CrmPriceRequests.Add(priceRequest);
                await tenantTwo.SaveChangesAsync();

                Assert.Equal(companyTwo, customer.CompanyId);
                Assert.Equal(companyTwo, call.CompanyId);
                Assert.Equal(companyTwo, priceRequest.CompanyId);
                var quotation = CreateQuotation(customer, "integration-owner-two");
                tenantTwo.CrmQuotations.Add(quotation);
                await tenantTwo.SaveChangesAsync();
                quotationTwoId = quotation.Id;
                Assert.Equal(companyTwo, quotation.CompanyId);
                Assert.Equal(companyTwo, quotation.Lines.Single().CompanyId);
            }

            await using (var tenantOneRead = CreateContext(companyOne))
            {
                Assert.Single(await tenantOneRead.CrmCustomers.AsNoTracking().ToListAsync());
                Assert.Single(await tenantOneRead.VoipCalls.AsNoTracking().ToListAsync());
                Assert.Single(await tenantOneRead.CrmPriceRequests.AsNoTracking().ToListAsync());
                Assert.Single(await tenantOneRead.CrmQuotations.AsNoTracking().ToListAsync());
                Assert.Single(await tenantOneRead.CrmQuotationLines.AsNoTracking().ToListAsync());
                Assert.Single(await tenantOneRead.CrmQuotationTechnicalSpecifications.AsNoTracking().ToListAsync());
                Assert.Single(await tenantOneRead.CrmQuotationAuditEvents.AsNoTracking().ToListAsync());
                Assert.Equal(customerOneId, (await tenantOneRead.CrmCustomers.AsNoTracking().SingleAsync()).Id);
            }

            await using (var tenantTwoRead = CreateContext(companyTwo))
            {
                Assert.Single(await tenantTwoRead.CrmCustomers.AsNoTracking().ToListAsync());
                Assert.Single(await tenantTwoRead.VoipCalls.AsNoTracking().ToListAsync());
                Assert.Single(await tenantTwoRead.CrmPriceRequests.AsNoTracking().ToListAsync());
                Assert.Single(await tenantTwoRead.CrmQuotations.AsNoTracking().ToListAsync());
                Assert.Single(await tenantTwoRead.CrmQuotationLines.AsNoTracking().ToListAsync());
                Assert.Single(await tenantTwoRead.CrmQuotationTechnicalSpecifications.AsNoTracking().ToListAsync());
                Assert.Single(await tenantTwoRead.CrmQuotationAuditEvents.AsNoTracking().ToListAsync());
                Assert.Equal(customerTwoId, (await tenantTwoRead.CrmCustomers.AsNoTracking().SingleAsync()).Id);
            }

            await using (var crossTenantWrite = CreateContext(companyTwo))
            {
                var foreignCustomer = new CrmCustomer
                {
                    Id = customerOneId,
                    CompanyId = companyOne,
                    Name = "Attempted cross-tenant modification",
                    OwnerUserId = "attacker"
                };
                crossTenantWrite.Attach(foreignCustomer);
                crossTenantWrite.Entry(foreignCustomer).Property(x => x.Name).IsModified = true;

                Assert.Throws<InvalidOperationException>(() => crossTenantWrite.SaveChanges());
            }

            await using (var crossTenantQuotationWrite = CreateContext(companyTwo))
            {
                var foreignQuotation = new CrmQuotation
                {
                    Id = quotationOneId,
                    CompanyId = companyOne,
                    CustomerId = customerOneId,
                    DocumentNumber = "tampered",
                    CurrencyCode = "IRR",
                    OwnerUserId = "attacker",
                    CreatedByUserId = "attacker"
                };
                crossTenantQuotationWrite.Attach(foreignQuotation);
                crossTenantQuotationWrite.Entry(foreignQuotation).Property(x => x.DocumentNumber).IsModified = true;
                Assert.Throws<InvalidOperationException>(() => crossTenantQuotationWrite.SaveChanges());
            }
            await using (var missingScope = CreateContext(null))
            {
                missingScope.CrmCustomers.Add(new CrmCustomer
                {
                    Name = "Must not be persisted",
                    OwnerUserId = "no-company"
                });
                await Assert.ThrowsAsync<InvalidOperationException>(() => missingScope.SaveChangesAsync());
                Assert.Empty(await missingScope.CrmCustomers.AsNoTracking().ToListAsync());
                missingScope.CrmQuotations.Add(new CrmQuotation { DocumentNumber = "NO-TENANT", CurrencyCode = "IRR", OwnerUserId = "no-company", CreatedByUserId = "no-company" });
                await Assert.ThrowsAsync<InvalidOperationException>(() => missingScope.SaveChangesAsync());
                Assert.Empty(await missingScope.CrmQuotations.AsNoTracking().ToListAsync());
            }
        }
        finally
        {
            await CleanupAsync(companyOne, companyTwo);
        }
    }
}
