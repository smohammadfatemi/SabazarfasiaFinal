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
    }    [Fact]
    public async Task SqlServer_ForeignExportCostsAreCompanyScopedAndEnforceDatabaseChecks()
    {
        var companyOne = NewCompanyId();
        var companyTwo = NewCompanyId();
        while (companyTwo == companyOne) companyTwo = NewCompanyId();

        static async Task<(int SalesOrderId, int ExportOrderId, int CostId)> SeedAsync(int companyId, string suffix)
        {
            await using var context = CreateContext(companyId);
            var customer = new CrmCustomer
            {
                CompanyId = -1,
                Name = "Export cost SQL customer " + suffix,
                OwnerUserId = "export-cost-integration-" + suffix
            };
            context.CrmCustomers.Add(customer);
            await context.SaveChangesAsync();

            var salesOrder = new SalesOrder
            {
                CompanyId = -1,
                OrderNumber = "SO-EXPORT-" + suffix,
                CustomerId = customer.Id,
                CurrencyCode = "USD",
                OwnerUserId = "export-cost-integration-" + suffix,
                CreatedByUserId = "export-cost-integration-" + suffix,
                Subtotal = 1000m,
                GrandTotal = 1000m
            };
            context.SalesOrders.Add(salesOrder);
            await context.SaveChangesAsync();

            var exportOrder = new ForeignExportOrder
            {
                CompanyId = -1,
                SalesOrderId = salesOrder.Id,
                ExportContractNumber = "EX-" + suffix,
                DestinationCountry = "Turkey",
                DestinationPort = "Istanbul",
                IncotermsCode = "FOB",
                PaymentInstrument = "TT",
                CreatedByUserId = "export-cost-integration-" + suffix
            };
            context.ForeignExportOrders.Add(exportOrder);
            await context.SaveChangesAsync();

            var cost = new ForeignExportCost
            {
                CompanyId = -1,
                ForeignExportOrderId = exportOrder.Id,
                Category = ForeignExportCostCategory.CustomsDuty,
                Description = "Customs duty SQL integration",
                ExpenseDate = new DateOnly(2026, 12, 31),
                Amount = 100m,
                CurrencyCode = "USD",
                RateToBaseSnapshot = 40m,
                BaseAmountSnapshot = 4000m,
                CreatedByUserId = "export-cost-integration-" + suffix
            };
            context.ForeignExportCosts.Add(cost);
            await context.SaveChangesAsync();

            Assert.Equal(companyId, customer.CompanyId);
            Assert.Equal(companyId, salesOrder.CompanyId);
            Assert.Equal(companyId, exportOrder.CompanyId);
            Assert.Equal(companyId, cost.CompanyId);
            return (salesOrder.Id, exportOrder.Id, cost.Id);
        }

        try
        {
            var one = await SeedAsync(companyOne, Guid.NewGuid().ToString("N")[..12]);
            var two = await SeedAsync(companyTwo, Guid.NewGuid().ToString("N")[..12]);

            await using (var tenantOneRead = CreateContext(companyOne))
            {
                var cost = await tenantOneRead.ForeignExportCosts.SingleAsync();
                Assert.Equal(one.CostId, cost.Id);
                Assert.Equal(one.ExportOrderId, cost.ForeignExportOrderId);
            }

            await using (var tenantTwoRead = CreateContext(companyTwo))
            {
                var cost = await tenantTwoRead.ForeignExportCosts.SingleAsync();
                Assert.Equal(two.CostId, cost.Id);
                Assert.NotEqual(one.CostId, cost.Id);
            }

            await using (var crossTenantWrite = CreateContext(companyTwo))
            {
                var foreignCost = new ForeignExportCost
                {
                    Id = one.CostId,
                    CompanyId = companyOne,
                    ForeignExportOrderId = one.ExportOrderId,
                    Category = ForeignExportCostCategory.CustomsDuty,
                    Description = "Attempted cross-tenant cost edit",
                    ExpenseDate = new DateOnly(2026, 12, 31),
                    Amount = 100m,
                    CurrencyCode = "USD",
                    RateToBaseSnapshot = 40m,
                    BaseAmountSnapshot = 4000m,
                    CreatedByUserId = "attacker"
                };
                crossTenantWrite.Attach(foreignCost);
                crossTenantWrite.Entry(foreignCost).Property(x => x.Description).IsModified = true;
                await Assert.ThrowsAsync<InvalidOperationException>(() => crossTenantWrite.SaveChangesAsync());
            }

            await using (var missingScope = CreateContext(null))
            {
                missingScope.ForeignExportCosts.Add(new ForeignExportCost
                {
                    ForeignExportOrderId = one.ExportOrderId,
                    Category = ForeignExportCostCategory.OtherDirect,
                    Description = "Missing company scope",
                    ExpenseDate = new DateOnly(2026, 12, 31),
                    Amount = 1m,
                    CurrencyCode = "IRR",
                    RateToBaseSnapshot = 1m,
                    BaseAmountSnapshot = 1m,
                    CreatedByUserId = "no-company"
                });
                await Assert.ThrowsAsync<InvalidOperationException>(() => missingScope.SaveChangesAsync());
            }

            await using (var invalidAmount = CreateContext(companyOne))
            {
                invalidAmount.ForeignExportCosts.Add(new ForeignExportCost
                {
                    CompanyId = -1,
                    ForeignExportOrderId = one.ExportOrderId,
                    Category = ForeignExportCostCategory.CustomsDuty,
                    Description = "Invalid zero amount",
                    ExpenseDate = new DateOnly(2026, 12, 31),
                    Amount = 0m,
                    CurrencyCode = "USD",
                    RateToBaseSnapshot = 40m,
                    BaseAmountSnapshot = 0m,
                    CreatedByUserId = "integration"
                });
                await Assert.ThrowsAsync<DbUpdateException>(() => invalidAmount.SaveChangesAsync());
            }
        }
        finally
        {
            await using var cleanup = CreateContext(null);
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignExportCosts] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignExportOrders] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [SalesOrders] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmCustomers] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
        }
    }    [Fact]
    public async Task SqlServer_ExportChainPersistsCustomsLinesShipmentsContainersCostsAndEvidence()
    {
        var companyOne = NewCompanyId();
        var companyTwo = NewCompanyId();
        while (companyTwo == companyOne) companyTwo = NewCompanyId();

        static async Task<(int ExportOrderId, int DeclarationId, int ShipmentId, int ContainerId, int CostId, int DocumentId)> SeedChainAsync(int companyId, string suffix)
        {
            await using var context = CreateContext(companyId);
            var actor = "export-chain-integration-" + suffix;
            var customer = new CrmCustomer
            {
                CompanyId = -1,
                Name = "Export chain customer " + suffix,
                OwnerUserId = actor
            };
            context.CrmCustomers.Add(customer);
            await context.SaveChangesAsync();

            var salesOrder = new SalesOrder
            {
                CompanyId = -1,
                OrderNumber = "SO-CHAIN-" + suffix,
                CustomerId = customer.Id,
                CurrencyCode = "USD",
                OwnerUserId = actor,
                CreatedByUserId = actor,
                Subtotal = 3000m,
                GrandTotal = 3000m
            };
            context.SalesOrders.Add(salesOrder);
            await context.SaveChangesAsync();

            var exportOrder = new ForeignExportOrder
            {
                CompanyId = -1,
                SalesOrderId = salesOrder.Id,
                ExportContractNumber = "EX-CHAIN-" + suffix,
                DestinationCountry = "Turkey",
                DestinationPort = "Istanbul",
                IncotermsCode = "FOB",
                PaymentInstrument = "TT",
                Status = ForeignExportOrderStatus.Shipped,
                CreatedByUserId = actor
            };
            context.ForeignExportOrders.Add(exportOrder);
            await context.SaveChangesAsync();

            var declaration = new ForeignCustomsDeclaration
            {
                CompanyId = -1,
                ForeignExportOrderId = exportOrder.Id,
                DeclarationNumber = "CUS-CHAIN-" + suffix,
                HsCode = "392390",
                GoodsDescription = "Export goods integration chain",
                CustomsOffice = "Istanbul Customs",
                CountryOfOrigin = "Iran",
                DeclaredValue = 3000m,
                DeclaredValueCurrencyCode = "USD",
                NetWeightKg = 3000m,
                GrossWeightKg = 3200m,
                PackageCount = 100,
                Status = ForeignCustomsDeclarationStatus.Cleared,
                ClearedAtUtc = DateTime.UtcNow,
                CreatedByUserId = actor
            };
            context.ForeignCustomsDeclarations.Add(declaration);
            await context.SaveChangesAsync();

            context.ForeignCustomsDeclarationLines.AddRange(
                new ForeignCustomsDeclarationLine
                {
                    CompanyId = -1, ForeignCustomsDeclarationId = declaration.Id, LineNumber = 1,
                    HsCode = "392390", GoodsDescription = "Export item one", CountryOfOrigin = "Iran",
                    Quantity = 100m, PackageCount = 50, Unit = "pcs", NetWeightKg = 1000m,
                    GrossWeightKg = 1100m, DeclaredValue = 1000m, CurrencyCode = "USD"
                },
                new ForeignCustomsDeclarationLine
                {
                    CompanyId = -1, ForeignCustomsDeclarationId = declaration.Id, LineNumber = 2,
                    HsCode = "392390", GoodsDescription = "Export item two", CountryOfOrigin = "Iran",
                    Quantity = 200m, PackageCount = 50, Unit = "pcs", NetWeightKg = 2000m,
                    GrossWeightKg = 2100m, DeclaredValue = 2000m, CurrencyCode = "USD"
                });
            await context.SaveChangesAsync();

            var shipment = new ForeignExportShipment
            {
                CompanyId = -1,
                SalesOrderId = salesOrder.Id,
                ForeignExportOrderId = exportOrder.Id,
                ForeignCustomsDeclarationId = declaration.Id,
                ShipmentNumber = "SHP-CHAIN-" + suffix,
                TransportMode = ForeignExportTransportMode.Sea,
                Status = ForeignExportShipmentStatus.CustomsCleared,
                CarrierName = "Integration Carrier",
                BillOfLadingNumber = "BL-" + suffix,
                ContainerNumber = "TSTU" + suffix.PadRight(7, '0'),
                SealNumber = "SEAL-" + suffix,
                VesselOrFlightNumber = "VESSEL-01",
                DeparturePort = "Bandar Abbas",
                DestinationPort = "Istanbul",
                FreightAmount = 500m,
                FreightCurrencyCode = "USD",
                InsuranceAmount = 100m,
                InsuranceCurrencyCode = "USD",
                CreatedByUserId = actor
            };
            context.ForeignExportShipments.Add(shipment);
            await context.SaveChangesAsync();

            var container = new ForeignExportShipmentContainer
            {
                CompanyId = -1,
                ShipmentId = shipment.Id,
                ContainerNumber = "TSTU" + suffix.PadRight(7, '0'),
                SealNumber = "SEAL-" + suffix,
                ContainerType = "Dry",
                SizeCode = "40HC",
                TareWeightKg = 4000m,
                VerifiedGrossMassKg = 6200m,
                PackageCount = 100,
                NetWeightKg = 3000m,
                GrossWeightKg = 2200m,
                Status = ForeignExportContainerStatus.Loaded,
                SealedAtUtc = DateTime.UtcNow,
                LoadedAtUtc = DateTime.UtcNow,
                CreatedByUserId = actor
            };
            // The gross goods weight must cover net goods weight; VGM includes tare plus gross goods weight.
            container.GrossWeightKg = 3200m;
            container.VerifiedGrossMassKg = 7200m;
            context.ForeignExportShipmentContainers.Add(container);
            await context.SaveChangesAsync();

            var cost = new ForeignExportCost
            {
                CompanyId = -1,
                ForeignExportOrderId = exportOrder.Id,
                ShipmentId = shipment.Id,
                Category = ForeignExportCostCategory.CustomsDuty,
                Description = "Customs duty for export chain",
                ExpenseDate = new DateOnly(2026, 12, 31),
                Amount = 100m,
                CurrencyCode = "USD",
                RateToBaseSnapshot = 40m,
                BaseAmountSnapshot = 4000m,
                CreatedByUserId = actor
            };
            context.ForeignExportCosts.Add(cost);
            await context.SaveChangesAsync();

            var document = new ForeignTradeDocument
            {
                CompanyId = -1,
                RelatedEntityType = "Cost",
                RelatedEntityId = cost.Id,
                DocumentCategory = "CostReceipt",
                Title = "Customs cost receipt",
                OriginalFileName = "customs-receipt.pdf",
                FileExtension = ".pdf",
                ContentType = "application/pdf",
                StoredFileName = Guid.NewGuid().ToString("N") + ".pdf",
                Sha256 = new string('A', 64),
                FileSize = 1024,
                UploadedByUserId = actor
            };
            context.ForeignTradeDocuments.Add(document);
            await context.SaveChangesAsync();

            Assert.Equal(companyId, exportOrder.CompanyId);
            Assert.Equal(companyId, declaration.CompanyId);
            Assert.Equal(companyId, shipment.CompanyId);
            Assert.Equal(companyId, container.CompanyId);
            Assert.Equal(companyId, cost.CompanyId);
            Assert.Equal(companyId, document.CompanyId);
            return (exportOrder.Id, declaration.Id, shipment.Id, container.Id, cost.Id, document.Id);
        }

        try
        {
            var one = await SeedChainAsync(companyOne, Guid.NewGuid().ToString("N")[..8]);
            var two = await SeedChainAsync(companyTwo, Guid.NewGuid().ToString("N")[..8]);

            await using (var tenantOne = CreateContext(companyOne))
            {
                var declaration = await tenantOne.ForeignCustomsDeclarations.SingleAsync();
                var lines = await tenantOne.ForeignCustomsDeclarationLines
                    .Where(x => x.ForeignCustomsDeclarationId == one.DeclarationId).OrderBy(x => x.LineNumber).ToListAsync();
                var shipment = await tenantOne.ForeignExportShipments.SingleAsync();
                var container = await tenantOne.ForeignExportShipmentContainers.SingleAsync();
                var cost = await tenantOne.ForeignExportCosts.SingleAsync();
                var document = await tenantOne.ForeignTradeDocuments.SingleAsync();

                Assert.Equal(3000m, declaration.DeclaredValue);
                Assert.Equal(2, lines.Count);
                Assert.Equal(3000m, lines.Sum(x => x.NetWeightKg));
                Assert.Equal(3200m, lines.Sum(x => x.GrossWeightKg));
                Assert.Equal(100, lines.Sum(x => x.PackageCount));
                Assert.Equal(one.ShipmentId, shipment.Id);
                Assert.Equal(one.ContainerId, container.Id);
                Assert.Equal(ForeignExportContainerStatus.Loaded, container.Status);
                Assert.Equal(one.CostId, cost.Id);
                Assert.Equal(one.DocumentId, document.Id);
                Assert.Equal(cost.Id, document.RelatedEntityId);
                Assert.Equal("CostReceipt", document.DocumentCategory);
            }

            await using (var tenantTwo = CreateContext(companyTwo))
            {
                Assert.Single(await tenantTwo.ForeignExportOrders.ToListAsync());
                Assert.Single(await tenantTwo.ForeignCustomsDeclarations.ToListAsync());
                Assert.Equal(2, await tenantTwo.ForeignCustomsDeclarationLines.CountAsync());
                Assert.Single(await tenantTwo.ForeignExportShipments.ToListAsync());
                Assert.Single(await tenantTwo.ForeignExportShipmentContainers.ToListAsync());
                Assert.Single(await tenantTwo.ForeignExportCosts.ToListAsync());
                Assert.Single(await tenantTwo.ForeignTradeDocuments.ToListAsync());
                Assert.NotEqual(one.ExportOrderId, two.ExportOrderId);
            }

            await using (var duplicateLine = CreateContext(companyOne))
            {
                duplicateLine.ForeignCustomsDeclarationLines.Add(new ForeignCustomsDeclarationLine
                {
                    CompanyId = -1, ForeignCustomsDeclarationId = one.DeclarationId, LineNumber = 1,
                    HsCode = "392390", GoodsDescription = "Duplicate line", CountryOfOrigin = "Iran",
                    Quantity = 1m, PackageCount = 1, Unit = "pcs", NetWeightKg = 1m,
                    GrossWeightKg = 1m, DeclaredValue = 1m, CurrencyCode = "USD"
                });
                await Assert.ThrowsAsync<DbUpdateException>(() => duplicateLine.SaveChangesAsync());
            }

            await using (var invalidLineWeight = CreateContext(companyOne))
            {
                invalidLineWeight.ForeignCustomsDeclarationLines.Add(new ForeignCustomsDeclarationLine
                {
                    CompanyId = -1, ForeignCustomsDeclarationId = one.DeclarationId, LineNumber = 3,
                    HsCode = "392390", GoodsDescription = "Invalid weight line", CountryOfOrigin = "Iran",
                    Quantity = 1m, PackageCount = 1, Unit = "pcs", NetWeightKg = 100m,
                    GrossWeightKg = 50m, DeclaredValue = 1m, CurrencyCode = "USD"
                });
                await Assert.ThrowsAsync<DbUpdateException>(() => invalidLineWeight.SaveChangesAsync());
            }
        }
        finally
        {
            await using var cleanup = CreateContext(null);
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignTradeDocuments] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignExportCosts] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignExportShipmentContainers] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignExportShipments] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignCustomsDeclarationLines] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignCustomsDeclarations] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [ForeignExportOrders] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [SalesOrders] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmCustomers] WHERE [CompanyId] IN ({companyOne}, {companyTwo});");
        }
    }}
