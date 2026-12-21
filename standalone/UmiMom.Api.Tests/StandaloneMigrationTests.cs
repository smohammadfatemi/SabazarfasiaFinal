using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public sealed class StandaloneMigrationTests
{
    [Fact]
    public async Task Applies_Migrations_And_Persists_All_Independent_Product_Slices()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UmiMomDbContext>().UseSqlite(connection).Options;
        await using var db = new UmiMomDbContext(options);

        await db.Database.MigrateAsync();

        var project = new InvestmentProject { Code = "MIG-001", Title = "Migration test", CurrencyCode = "IRR", HorizonPeriods = 2 };
        db.Projects.Add(project);
        db.OrderEconomicCases.Add(new OrderEconomicCase
        {
            Code = "ORD-MIG-001", Title = "Order migration test", CurrencyCode = "IRR",
            Quantity = 10, NetUnitPrice = 100, VariableUnitCost = 40, IncrementalFixedCost = 0,
            OpportunityCost = 0, FinancingCost = 0, ExpectedRiskLoss = 0, TargetProfit = 0,
            WorkingCapitalNeed = 0, AvailableLiquidity = 0, BottleneckHoursRequired = 1,
            BottleneckHoursAvailable = 1, CapacityFeasible = true, DeliveryFeasible = true, HardBlocker = false
        });
        db.MarketSales.Add(new MarketSalesObservation { ProductCode = "P1", MarketSegment = "S1",
            RegionCode = "R1", UnitCode = "PCS", PeriodNumber = 1, SoldQuantity = 100,
            CapacityConstrained = false, DataQualityScore = 1, SourceName = "Native", SourceReference = "manual-entry" });
        db.MarketPrices.Add(new MarketPriceObservation { ProductCode = "P1", GradeSpecification = "G1",
            GeographyCode = "R1", CurrencyCode = "IRR", UnitCode = "PCS", ObservedOn = new DateOnly(2026, 12, 10),
            ObservedUnitPrice = 100, DeliveryTerms = "EXW", PaymentTerms = "CASH",
            SourceName = "Native", SourceReference = "manual-price" });
        db.MarketForecasts.Add(new MarketForecastRun { ProductCode = "P1", MarketSegment = "S1",
            RegionCode = "R1", UnitCode = "PCS", ForecastPeriodNumber = 2, SelectedMethod = "Naive",
            ForecastQuantity = 100, LowerQuantity = 90, UpperQuantity = 110, Mae = 10, Rmse = 10,
            Wape = 0.1m, Bias = 0, TrainingObservations = 4, BacktestObservations = 3,
            ModelVersion = "test", SnapshotHash = new string('A', 64) });
        db.ScheduleRuns.Add(new ScheduleRun { RequestJson = "{}", ResultJson = "{}", InputSnapshotHash = new string('B', 64),
            OptimizerVersion = "test", SolverVersion = "test", Status = "OPTIMAL", Objective = "MINIMIZE_MAKESPAN",
            Makespan = 5, ValidationPassed = true, RequiresHumanApproval = true, DispatchIssued = false });
        var opportunity = new MarketOpportunity { Code = "OPP-MIG-001", Title = "Opportunity migration",
            ProductCode = "P1", MarketSegment = "S1", RegionCode = "R1", UnitCode = "PCS", CurrencyCode = "IRR" };
        db.MarketOpportunities.Add(opportunity);
        db.MarketOpportunityScores.Add(new MarketOpportunityScoreSnapshot { OpportunityId = opportunity.Id,
            OpportunityVersion = 1, ScoringVersion = "test", CapacityStatus = "UNKNOWN",
            RecommendedAction = "REVIEW", ReasonsJson = "[]", FeatureSnapshotJson = "{}",
            SnapshotHash = new string('C', 64) });
        var connector = new ExternalConnectorProfile { Name = "Portal Read Only", Provider = "SQLSERVER",
            ServerName = "192.168.10.10", DatabaseName = "SabaWorkPortal", DefaultSchema = "dbo",
            SecretReference = "UMIMOM_CONNECTOR_PORTAL_READONLY",
            AllowedObjectsJson = "[{\"schema\":\"dbo\",\"table\":\"Sales\",\"keyColumn\":\"Id\",\"columns\":[\"Id\"]}]" };
        db.ExternalConnectorProfiles.Add(connector);
        db.ExternalDataSnapshots.Add(new ExternalDataSnapshot { ConnectorProfile = connector,
            SourceSchema = "dbo", SourceTable = "Sales", TargetKey = "تولید.دستورهای_تولید", Truncated = true, RequestedColumnsJson = "[\"Id\"]",
            RowCount = 1, RowsJson = "[{\"Id\":1}]", SnapshotHash = new string('D', 64) });
        var rawMaterial = new UmiMomEngineeringItem { ProjectId = project.Id, Code = "AL-RAW",
            Name = "آلومینیوم", ItemType = UmiMomEngineeringItemType.RawMaterial, UnitCode = "KG" };
        var finishedProduct = new UmiMomEngineeringItem { ProjectId = project.Id, Code = "POT-FG",
            Name = "ظرف نچسب", ItemType = UmiMomEngineeringItemType.FinishedProduct, UnitCode = "PCS" };
        db.EngineeringItems.AddRange(rawMaterial, finishedProduct);
        var bom = new UmiMomEngineeringBom { ProjectId = project.Id, ProductItemId = finishedProduct.Id,
            Version = "V1", OutputQuantity = 1m, EffectiveFrom = new DateOnly(2026, 12, 1) };
        db.EngineeringBoms.Add(bom);
        db.EngineeringBomLines.Add(new UmiMomEngineeringBomLine { BomId = bom.Id, ComponentItemId = rawMaterial.Id,
            QuantityPerOutput = 0.8m, ScrapAllowancePercent = 2m, Sequence = 1 });
        var workCenter = new UmiMomWorkCenter { ProjectId = project.Id, Code = "PRESS-01",
            Name = "پرس شکل‌دهی", AvailableMinutesPerShift = 480, ShiftsPerDay = 2, EfficiencyPercent = 85m };
        db.WorkCenters.Add(workCenter);
        db.RoutingOperations.Add(new UmiMomRoutingOperation { ProjectId = project.Id, ProductItemId = finishedProduct.Id,
            WorkCenterId = workCenter.Id, Sequence = 1, OperationCode = "FORM", OperationName = "شکل‌دهی",
            SetupMinutes = 10m, RunMinutesPerUnit = 2m, EffectiveFrom = new DateOnly(2026, 12, 1) });
        var inventoryLot = new UmiMomInventoryLot { ProjectId = project.Id, ItemId = rawMaterial.Id,
            LotCode = "AL-LOT-001", WarehouseCode = "MAIN", OnHandQuantity = 10m,
            ReservedQuantity = 0m, UnitCost = 125m, ReceivedOn = new DateOnly(2026, 12, 1),
            QualityStatus = UmiMomInventoryQualityStatus.Quarantine };
        db.InventoryLots.Add(inventoryLot);
        db.InventoryMovements.Add(new UmiMomInventoryMovement { ProjectId = project.Id, LotId = inventoryLot.Id,
            MovementType = UmiMomInventoryMovementType.Receipt, Quantity = 10m,
            ReferenceCode = "AL-LOT-001", Notes = "ورود آزمایشی" });
        db.MaterialReservations.Add(new UmiMomMaterialReservation { ReservationBatchId = Guid.NewGuid(),
            ProjectId = project.Id, ProductItemId = finishedProduct.Id, ItemId = rawMaterial.Id,
            LotId = inventoryLot.Id, ReferenceCode = "WO-001", Quantity = 2m });
        await db.SaveChangesAsync();

        Assert.Equal(1, await db.Projects.CountAsync());
        Assert.Equal(1, await db.OrderEconomicCases.CountAsync());
        Assert.Equal(1, await db.MarketSales.CountAsync());
        Assert.Equal(1, await db.MarketPrices.CountAsync());
        Assert.Equal(1, await db.MarketForecasts.CountAsync());
        Assert.Equal(1, await db.ScheduleRuns.CountAsync());
        Assert.Equal(1, await db.MarketOpportunities.CountAsync());
        Assert.Equal(1, await db.MarketOpportunityScores.CountAsync());
        Assert.Equal(1, await db.ExternalConnectorProfiles.CountAsync());
        Assert.Equal(1, await db.ExternalDataSnapshots.CountAsync());
        Assert.Equal(2, await db.EngineeringItems.CountAsync());
        Assert.Equal(1, await db.EngineeringBoms.CountAsync());
        Assert.Equal(1, await db.EngineeringBomLines.CountAsync());
        Assert.Equal(1, await db.WorkCenters.CountAsync());
        Assert.Equal(1, await db.RoutingOperations.CountAsync());
        Assert.Equal(1, await db.InventoryLots.CountAsync());
        Assert.Equal(1, await db.InventoryMovements.CountAsync());
        Assert.Equal(1, await db.MaterialReservations.CountAsync());
        var savedSnapshot = await db.ExternalDataSnapshots.SingleAsync();
        Assert.Equal("تولید.دستورهای_تولید", savedSnapshot.TargetKey);
        Assert.True(savedSnapshot.Truncated);
        Assert.Equal(14, (await db.Database.GetAppliedMigrationsAsync()).Count());
        await using var identityCommand = connection.CreateCommand();
        identityCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'AspNetUsers'";
        Assert.Equal(1L, (long)(await identityCommand.ExecuteScalarAsync())!);
    }
}
