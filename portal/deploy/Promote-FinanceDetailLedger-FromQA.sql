/*
  Production data promotion for Finance Stage 3.
  Run ONLY after a verified full backup and after both EF migrations are applied
  to SabaWorkPortal. Source is the validated QA clone.
  This script preserves all source balances and does not import the six missing
  historical source documents or alter debit/credit amounts.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'SabaWorkPortal'
    THROW 51000, 'Run this script in SabaWorkPortal only.', 1;
IF DB_ID(N'SabaWorkPortal_FinanceQA_20261215') IS NULL
    THROW 51001, 'Validated Finance QA database was not found.', 1;
IF OBJECT_ID(N'dbo.FinanceDetailAccounts', N'U') IS NULL
   OR COL_LENGTH(N'dbo.FinanceJournalLines', N'DetailAccountId') IS NULL
    THROW 51002, 'Stage 3 schema migrations must be applied first.', 1;

DECLARE @SourceDetailCount int = (SELECT COUNT(*) FROM [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceDetailAccounts);
DECLARE @SourceMappingCount int = (SELECT COUNT(*) FROM [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceAccountDetailMappings);
DECLARE @SourceLineCount int = (SELECT COUNT(*) FROM [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceJournalLines WHERE DetailAccountId IS NOT NULL);
DECLARE @InsertedDetailCount int = 0, @InsertedMappingCount int = 0, @UpdatedLineCount int = 0;
DECLARE @Level int = 1;

IF @SourceDetailCount = 0 OR @SourceMappingCount = 0 OR @SourceLineCount = 0
    THROW 51003, 'QA snapshot is unexpectedly empty; promotion stopped.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    SET IDENTITY_INSERT dbo.FinanceDetailAccounts ON;
    WHILE @Level <= 8
    BEGIN
        DECLARE @BeforeDetails int = (SELECT COUNT(*) FROM dbo.FinanceDetailAccounts);
        INSERT INTO dbo.FinanceDetailAccounts
            (Id, CompanyId, Code, Name, [Level], ParentDetailAccountId, IsActive,
             RequiresReview, ReviewNote, CreatedAtUtc, SourceDetailAccountId, SourceFiscalPeriodId)
        SELECT q.Id, q.CompanyId, q.Code, q.Name, q.[Level], q.ParentDetailAccountId, q.IsActive,
               q.RequiresReview, q.ReviewNote, q.CreatedAtUtc, q.SourceDetailAccountId, q.SourceFiscalPeriodId
        FROM [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceDetailAccounts q
        WHERE q.[Level] = @Level
          AND NOT EXISTS (SELECT 1 FROM dbo.FinanceDetailAccounts p
                          WHERE p.CompanyId=q.CompanyId AND p.Id=q.Id);
        SET @InsertedDetailCount += (SELECT COUNT(*) FROM dbo.FinanceDetailAccounts) - @BeforeDetails;
        SET @Level += 1;
    END;
    SET IDENTITY_INSERT dbo.FinanceDetailAccounts OFF;

    IF EXISTS (
        SELECT 1
        FROM dbo.FinanceDetailAccounts p
        JOIN [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceDetailAccounts q
          ON q.CompanyId=p.CompanyId AND q.Id=p.Id
        WHERE ISNULL(p.Code,N'')<>ISNULL(q.Code,N'')
           OR ISNULL(p.Name,N'')<>ISNULL(q.Name,N'')
           OR p.[Level]<>q.[Level]
           OR ISNULL(p.ParentDetailAccountId,-1)<>ISNULL(q.ParentDetailAccountId,-1)
           OR p.RequiresReview<>q.RequiresReview
    )
        THROW 51004, 'Existing detail account identity conflicts with QA; no overwrite performed.', 1;

    SET IDENTITY_INSERT dbo.FinanceAccountDetailMappings ON;
    DECLARE @BeforeMappings int = (SELECT COUNT(*) FROM dbo.FinanceAccountDetailMappings);
    INSERT INTO dbo.FinanceAccountDetailMappings
        (Id, CompanyId, FiscalPeriodId, AccountId, DetailAccountId, IsRequired,
         SourceDetailAccountId, SourceFiscalPeriodId, RequiresReview, ReviewNote, CreatedAtUtc)
    SELECT q.Id, q.CompanyId, q.FiscalPeriodId, q.AccountId, q.DetailAccountId, q.IsRequired,
           q.SourceDetailAccountId, q.SourceFiscalPeriodId, q.RequiresReview, q.ReviewNote, q.CreatedAtUtc
    FROM [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceAccountDetailMappings q
    WHERE NOT EXISTS (SELECT 1 FROM dbo.FinanceAccountDetailMappings p
                      WHERE p.CompanyId=q.CompanyId AND p.Id=q.Id);
    SET @InsertedMappingCount = (SELECT COUNT(*) FROM dbo.FinanceAccountDetailMappings) - @BeforeMappings;
    SET IDENTITY_INSERT dbo.FinanceAccountDetailMappings OFF;
    IF EXISTS (
        SELECT 1
        FROM dbo.FinanceAccountDetailMappings p
        JOIN [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceAccountDetailMappings q
          ON q.CompanyId=p.CompanyId AND q.Id=p.Id
        WHERE p.FiscalPeriodId<>q.FiscalPeriodId OR p.AccountId<>q.AccountId
           OR p.DetailAccountId<>q.DetailAccountId OR p.IsRequired<>q.IsRequired
           OR ISNULL(p.SourceDetailAccountId,-1)<>ISNULL(q.SourceDetailAccountId,-1)
           OR ISNULL(p.SourceFiscalPeriodId,-1)<>ISNULL(q.SourceFiscalPeriodId,-1)
           OR p.RequiresReview<>q.RequiresReview
           OR ISNULL(p.ReviewNote,N'')<>ISNULL(q.ReviewNote,N'')
    )
        THROW 51009, 'Existing account-detail mapping identity conflicts with QA.', 1;

    IF EXISTS (
        SELECT 1
        FROM [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceJournalLines q
        LEFT JOIN dbo.FinanceJournalLines p ON p.CompanyId=q.CompanyId AND p.Id=q.Id
        WHERE q.DetailAccountId IS NOT NULL
          AND (p.Id IS NULL OR p.AccountId<>q.AccountId OR p.JournalId<>q.JournalId
               OR (p.DetailAccountId IS NOT NULL AND p.DetailAccountId<>q.DetailAccountId))
    )
        THROW 51005, 'Source detail line cannot be safely matched to the production journal line.', 1;

    UPDATE p
       SET p.DetailAccountId=q.DetailAccountId
    FROM dbo.FinanceJournalLines p
    JOIN [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceJournalLines q
      ON q.CompanyId=p.CompanyId AND q.Id=p.Id
    WHERE q.DetailAccountId IS NOT NULL AND p.DetailAccountId IS NULL;
    SET @UpdatedLineCount = @@ROWCOUNT;

    IF (SELECT COUNT(*) FROM dbo.FinanceDetailAccounts) <> @SourceDetailCount
        THROW 51006, 'Detail account count does not match QA after promotion.', 1;
    IF (SELECT COUNT(*) FROM dbo.FinanceAccountDetailMappings) <> @SourceMappingCount
        THROW 51007, 'Account-detail mapping count does not match QA after promotion.', 1;
    IF EXISTS (
        SELECT 1
        FROM [SabaWorkPortal_FinanceQA_20261215].dbo.FinanceJournalLines q
        JOIN dbo.FinanceJournalLines p ON p.CompanyId=q.CompanyId AND p.Id=q.Id
        WHERE ISNULL(p.DetailAccountId,-1)<>ISNULL(q.DetailAccountId,-1)
    )
        THROW 51010, 'Production detail assignments differ from the validated QA snapshot.', 1;
    IF (SELECT COUNT(*) FROM dbo.FinanceJournalLines WHERE DetailAccountId IS NOT NULL) <> @SourceLineCount
        THROW 51008, 'Detail-linked journal line count does not match QA after promotion.', 1;

    COMMIT TRANSACTION;

    SELECT @SourceDetailCount AS QaDetailAccounts,
           @InsertedDetailCount AS InsertedDetailAccounts,
           @SourceMappingCount AS QaAccountDetailMappings,
           @InsertedMappingCount AS InsertedMappings,
           @SourceLineCount AS QaDetailLinkedLines,
           @UpdatedLineCount AS UpdatedProductionLines,
           (SELECT COUNT(*) FROM dbo.FinanceDetailAccounts) AS ProductionDetailAccounts,
           (SELECT COUNT(*) FROM dbo.FinanceAccountDetailMappings) AS ProductionMappings,
           (SELECT COUNT(*) FROM dbo.FinanceJournalLines WHERE DetailAccountId IS NOT NULL) AS ProductionDetailLinkedLines;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    BEGIN TRY SET IDENTITY_INSERT dbo.FinanceAccountDetailMappings OFF; END TRY BEGIN CATCH END CATCH;
    BEGIN TRY SET IDENTITY_INSERT dbo.FinanceDetailAccounts OFF; END TRY BEGIN CATCH END CATCH;
    THROW;
END CATCH;
