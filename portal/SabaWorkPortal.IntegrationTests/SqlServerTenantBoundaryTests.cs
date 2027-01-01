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

    private static async Task CleanupAsync(params int[] companyIds)
    {
        await using var cleanup = CreateContext(null);
        foreach (var companyId in companyIds)
        {
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [ProjectMilestones] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [ProjectProgressReports] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [ProjectBaselines] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [ProjectRisks] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [ProjectPhases] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [Projects] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [VoipCalls] WHERE [CompanyId] = {companyId};");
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
            int customerTwoId;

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
            }

            await using (var tenantOneRead = CreateContext(companyOne))
            {
                Assert.Single(await tenantOneRead.CrmCustomers.AsNoTracking().ToListAsync());
                Assert.Single(await tenantOneRead.VoipCalls.AsNoTracking().ToListAsync());
                Assert.Single(await tenantOneRead.CrmPriceRequests.AsNoTracking().ToListAsync());
                Assert.Equal(customerOneId, (await tenantOneRead.CrmCustomers.AsNoTracking().SingleAsync()).Id);
            }

            await using (var tenantTwoRead = CreateContext(companyTwo))
            {
                Assert.Single(await tenantTwoRead.CrmCustomers.AsNoTracking().ToListAsync());
                Assert.Single(await tenantTwoRead.VoipCalls.AsNoTracking().ToListAsync());
                Assert.Single(await tenantTwoRead.CrmPriceRequests.AsNoTracking().ToListAsync());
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

            await using (var missingScope = CreateContext(null))
            {
                missingScope.CrmCustomers.Add(new CrmCustomer
                {
                    Name = "Must not be persisted",
                    OwnerUserId = "no-company"
                });
                await Assert.ThrowsAsync<InvalidOperationException>(() => missingScope.SaveChangesAsync());
                Assert.Empty(await missingScope.CrmCustomers.AsNoTracking().ToListAsync());
            }
        }
        finally
        {
            await CleanupAsync(companyOne, companyTwo);
        }
    }

    [Fact]
    public async Task SqlServer_ProjectControlRecordsAreTenantScopedAndPhaseLinksCannotCrossCompanies()
    {
        var companyOne = NewCompanyId();
        var companyTwo = NewCompanyId();
        while (companyTwo == companyOne) companyTwo = NewCompanyId();
        var projectOneId = 0;
        var phaseOneId = 0;

        try
        {
            await using (var tenantOne = CreateContext(companyOne))
            {
                var project = new WorkProject
                {
                    CompanyId = -1, Name = "Project control SQL test", OwnerId = "integration-owner-one",
                    DateStart = DateTime.UtcNow.Date, DateEnd = DateTime.UtcNow.Date.AddDays(45),
                    Status = "در حال انجام"
                };
                tenantOne.Projects.Add(project);
                await tenantOne.SaveChangesAsync();
                projectOneId = project.Id;

                var phase = new ProjectPhase
                {
                    CompanyId = -1, ProjectId = project.Id, Name = "Planning", OwnerUserId = "integration-owner-one",
                    SequenceOrder = 1, PlannedStart = DateTime.UtcNow.Date, PlannedEnd = DateTime.UtcNow.Date.AddDays(10)
                };
                tenantOne.ProjectPhases.Add(phase);
                await tenantOne.SaveChangesAsync();
                phaseOneId = phase.Id;

                tenantOne.ProjectMilestones.Add(new ProjectMilestone
                {
                    CompanyId = -1, ProjectId = project.Id, PhaseId = phase.Id, Title = "Gate 1",
                    OwnerUserId = "integration-owner-one", PlannedAt = DateTime.UtcNow.Date.AddDays(10)
                });
                tenantOne.ProjectRisks.Add(new ProjectRisk
                {
                    CompanyId = -1, ProjectId = project.Id, Title = "Supply delay", OwnerUserId = "integration-owner-one",
                    Probability = 3, Impact = 4, ResponsePlan = "Alternative supplier"
                });
                tenantOne.ProjectBaselines.Add(new ProjectBaseline
                {
                    CompanyId = -1, ProjectId = project.Id, Version = 1, Name = "Approved baseline",
                    BaselineStart = DateTime.UtcNow.Date, BaselineEnd = DateTime.UtcNow.Date.AddDays(45),
                    ApprovedBudget = 100000m, CurrencyCode = "IRR", CreatedByUserId = "integration-owner-one",
                    IsCurrent = true
                });
                tenantOne.ProjectProgressReports.Add(new ProjectProgressReport
                {
                    CompanyId = -1, ProjectId = project.Id, ReportDate = DateTime.UtcNow.Date,
                    PlannedPercent = 20, ActualPercent = 15, ActualCost = 18000m,
                    CurrencyCode = "IRR", ReportedByUserId = "integration-owner-one"
                });
                await tenantOne.SaveChangesAsync();

                Assert.Equal(companyOne, phase.CompanyId);
                Assert.All(await tenantOne.ProjectMilestones.ToListAsync(), x => Assert.Equal(companyOne, x.CompanyId));
                Assert.All(await tenantOne.ProjectRisks.ToListAsync(), x => Assert.Equal(companyOne, x.CompanyId));
                Assert.All(await tenantOne.ProjectBaselines.ToListAsync(), x => Assert.Equal(companyOne, x.CompanyId));
                Assert.All(await tenantOne.ProjectProgressReports.ToListAsync(), x => Assert.Equal(companyOne, x.CompanyId));
            }

            await using (var tenantTwo = CreateContext(companyTwo))
            {
                var project = new WorkProject
                {
                    CompanyId = -1, Name = "Second tenant project", OwnerId = "integration-owner-two",
                    DateStart = DateTime.UtcNow.Date, Status = "تعریف‌شده"
                };
                tenantTwo.Projects.Add(project);
                await tenantTwo.SaveChangesAsync();

                Assert.Empty(await tenantTwo.ProjectPhases.AsNoTracking().ToListAsync());
                Assert.Empty(await tenantTwo.ProjectMilestones.AsNoTracking().ToListAsync());
                Assert.Empty(await tenantTwo.ProjectRisks.AsNoTracking().ToListAsync());
                Assert.Empty(await tenantTwo.ProjectBaselines.AsNoTracking().ToListAsync());
                Assert.Empty(await tenantTwo.ProjectProgressReports.AsNoTracking().ToListAsync());

                tenantTwo.ProjectMilestones.Add(new ProjectMilestone
                {
                    CompanyId = -1, ProjectId = project.Id, PhaseId = phaseOneId, Title = "Cross-tenant phase",
                    OwnerUserId = "integration-owner-two", PlannedAt = DateTime.UtcNow.Date
                });
                await Assert.ThrowsAsync<DbUpdateException>(() => tenantTwo.SaveChangesAsync());
            }

            await using var verifyOne = CreateContext(companyOne);
            Assert.Equal(projectOneId, (await verifyOne.Projects.SingleAsync()).Id);
            Assert.Single(await verifyOne.ProjectPhases.ToListAsync());
            Assert.Single(await verifyOne.ProjectMilestones.ToListAsync());
            Assert.Single(await verifyOne.ProjectRisks.ToListAsync());
            Assert.Single(await verifyOne.ProjectBaselines.ToListAsync());
            Assert.Single(await verifyOne.ProjectProgressReports.ToListAsync());
        }
        finally
        {
            await CleanupAsync(companyOne, companyTwo);
        }
    }
    [Fact]
    public async Task SqlServer_ForeignTradeDocumentsAreCompanyScopedAndRejectCrossTenantWrites()
    {
        var companyOne = NewCompanyId();
        var companyTwo = NewCompanyId();
        while (companyTwo == companyOne) companyTwo = NewCompanyId();

        static ForeignTradeDocument NewDocument(string title, string userId) => new()
        {
            CompanyId = -1,
            RelatedEntityType = "Order",
            RelatedEntityId = 1,
            DocumentCategory = "Other",
            Title = title,
            OriginalFileName = "export-document.pdf",
            FileExtension = ".pdf",
            ContentType = "application/pdf",
            StoredFileName = Guid.NewGuid().ToString("N") + ".pdf",
            Sha256 = new string('A', 64),
            FileSize = 128,
            UploadedByUserId = userId
        };

        try
        {
            int documentOneId;
            await using (var tenantOne = CreateContext(companyOne))
            {
                var document = NewDocument("Tenant one export document", "integration-one");
                tenantOne.ForeignTradeDocuments.Add(document);
                await tenantOne.SaveChangesAsync();
                documentOneId = document.Id;
                Assert.Equal(companyOne, document.CompanyId);
            }

            await using (var tenantTwo = CreateContext(companyTwo))
            {
                var document = NewDocument("Tenant two export document", "integration-two");
                tenantTwo.ForeignTradeDocuments.Add(document);
                await tenantTwo.SaveChangesAsync();
                Assert.Equal(companyTwo, document.CompanyId);
            }

            await using (var tenantOneRead = CreateContext(companyOne))
            {
                var document = await tenantOneRead.ForeignTradeDocuments.SingleAsync();
                Assert.Equal(documentOneId, document.Id);
                Assert.Equal("Tenant one export document", document.Title);
            }

            await using (var tenantTwoRead = CreateContext(companyTwo))
            {
                var document = await tenantTwoRead.ForeignTradeDocuments.SingleAsync();
                Assert.Equal("Tenant two export document", document.Title);
            }

            await using (var crossTenantWrite = CreateContext(companyTwo))
            {
                var foreignDocument = NewDocument("Attempted cross-tenant edit", "attacker");
                foreignDocument.Id = documentOneId;
                foreignDocument.CompanyId = companyOne;
                crossTenantWrite.Attach(foreignDocument);
                crossTenantWrite.Entry(foreignDocument).Property(x => x.Title).IsModified = true;
                await Assert.ThrowsAsync<InvalidOperationException>(() => crossTenantWrite.SaveChangesAsync());
            }

            await using (var missingScope = CreateContext(null))
            {
                missingScope.ForeignTradeDocuments.Add(NewDocument("No company scope", "no-company"));
                await Assert.ThrowsAsync<InvalidOperationException>(() => missingScope.SaveChangesAsync());
            }
        }
        finally
        {
            await using var cleanup = CreateContext(null);
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignTradeDocuments] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
        }
    }}
