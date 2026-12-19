BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219165357_UmiMomInvestmentFeasibilityCases'
)
BEGIN
    CREATE TABLE [UmiMomInvestmentCases] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [CaseCode] nvarchar(40) NOT NULL,
        [Title] nvarchar(180) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Version] int NOT NULL,
        [HorizonPeriods] int NOT NULL,
        [DiscountRatePerPeriod] decimal(18,8) NOT NULL,
        [OpeningAvailableCash] decimal(18,4) NOT NULL,
        [CvarConfidence] decimal(9,6) NOT NULL,
        [ModelVersion] nvarchar(80) NOT NULL,
        [AssumptionsJson] nvarchar(max) NOT NULL,
        [SourceSnapshotHash] nvarchar(64) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_UmiMomInvestmentCases] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomInvestmentCases_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomInvestmentCases_Ranges] CHECK ([Version] >= 1 AND [HorizonPeriods] >= 2 AND [DiscountRatePerPeriod] > -1 AND [CvarConfidence] > 0 AND [CvarConfidence] < 1 AND [OpeningAvailableCash] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219165357_UmiMomInvestmentFeasibilityCases'
)
BEGIN
    CREATE TABLE [UmiMomInvestmentScenarios] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [InvestmentCaseId] int NOT NULL,
        [ScenarioCode] nvarchar(40) NOT NULL,
        [ScenarioName] nvarchar(120) NOT NULL,
        [Probability] decimal(9,6) NOT NULL,
        CONSTRAINT [PK_UmiMomInvestmentScenarios] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomInvestmentScenarios_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomInvestmentScenarios_Probability] CHECK ([Probability] > 0 AND [Probability] <= 1),
        CONSTRAINT [FK_UmiMomInvestmentScenarios_UmiMomInvestmentCases_CompanyId_InvestmentCaseId] FOREIGN KEY ([CompanyId], [InvestmentCaseId]) REFERENCES [UmiMomInvestmentCases] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219165357_UmiMomInvestmentFeasibilityCases'
)
BEGIN
    CREATE TABLE [UmiMomInvestmentPeriods] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ScenarioId] bigint NOT NULL,
        [PeriodNumber] int NOT NULL,
        [Revenue] decimal(18,4) NOT NULL,
        [VariableOperatingCost] decimal(18,4) NOT NULL,
        [FixedOperatingCost] decimal(18,4) NOT NULL,
        [CapitalExpenditure] decimal(18,4) NOT NULL,
        [TaxPaid] decimal(18,4) NOT NULL,
        [ChangeInWorkingCapital] decimal(18,4) NOT NULL,
        [OtherNetCashFlow] decimal(18,4) NOT NULL,
        CONSTRAINT [PK_UmiMomInvestmentPeriods] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomInvestmentPeriods_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomInvestmentPeriods_NonNegativeDrivers] CHECK ([PeriodNumber] >= 1 AND [Revenue] >= 0 AND [VariableOperatingCost] >= 0 AND [FixedOperatingCost] >= 0 AND [CapitalExpenditure] >= 0 AND [TaxPaid] >= 0),
        CONSTRAINT [FK_UmiMomInvestmentPeriods_UmiMomInvestmentScenarios_CompanyId_ScenarioId] FOREIGN KEY ([CompanyId], [ScenarioId]) REFERENCES [UmiMomInvestmentScenarios] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219165357_UmiMomInvestmentFeasibilityCases'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UmiMomInvestmentCases_CompanyId_CaseCode_Version] ON [UmiMomInvestmentCases] ([CompanyId], [CaseCode], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219165357_UmiMomInvestmentFeasibilityCases'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UmiMomInvestmentPeriods_CompanyId_ScenarioId_PeriodNumber] ON [UmiMomInvestmentPeriods] ([CompanyId], [ScenarioId], [PeriodNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219165357_UmiMomInvestmentFeasibilityCases'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UmiMomInvestmentScenarios_CompanyId_InvestmentCaseId_ScenarioCode] ON [UmiMomInvestmentScenarios] ([CompanyId], [InvestmentCaseId], [ScenarioCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219165357_UmiMomInvestmentFeasibilityCases'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219165357_UmiMomInvestmentFeasibilityCases', N'10.0.16');
END;

COMMIT;
GO

