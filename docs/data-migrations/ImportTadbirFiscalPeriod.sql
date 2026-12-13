-- One-time historical import. Run exactly one source fiscal period per execution.
-- No live connection to Tadbir is created; source rows come from the read-only archive batch.
-- Source currency 1 was verified as USD (country: United States; historical rate retained per source row).
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @SourceFiscalPeriodId int = $(SourceFiscalPeriodId);
DECLARE @CompanyId int = (SELECT TOP (1) Id FROM dbo.Companies ORDER BY Id);
DECLARE @UserId nvarchar(450) = (SELECT TOP (1) Id FROM dbo.AspNetUsers ORDER BY Id);
DECLARE @BatchId int =
(
    SELECT TOP (1) Id
    FROM dbo.FinanceTadbirImportBatches
    WHERE CompanyId = @CompanyId AND Status = 'Completed' AND IsReadOnlyArchive = 1
    ORDER BY ImportedAtUtc DESC, Id DESC
);
DECLARE @PortalPeriodId int;
DECLARE @PeriodStart date;
DECLARE @PeriodEnd date;
DECLARE @Now datetime2 = SYSUTCDATETIME();
DECLARE @DocumentCount int = 0;
DECLARE @PostedCount int = 0;
DECLARE @ReviewCount int = 0;
DECLARE @ImportedLineCount int = 0;
DECLARE @OmittedLineCount int = 0;

IF @CompanyId IS NULL OR @UserId IS NULL OR @BatchId IS NULL
    THROW 51100, 'Company, importing user, or completed Tadbir archive batch is missing.', 1;

SELECT @PortalPeriodId = Id, @PeriodStart = StartDate, @PeriodEnd = EndDate
FROM dbo.FinanceFiscalPeriods
WHERE CompanyId = @CompanyId
  AND Code = CONCAT('TAD-', @SourceFiscalPeriodId);

IF @PortalPeriodId IS NULL
    THROW 51101, 'The matching Portal fiscal period was not found.', 1;

IF EXISTS
(
    SELECT 1 FROM dbo.FinanceTadbirJournalImports
    WHERE CompanyId = @CompanyId AND SourceFiscalPeriodId = @SourceFiscalPeriodId
)
    THROW 51102, 'This Tadbir fiscal period has already been imported.', 1;

IF EXISTS
(
    SELECT 1 FROM dbo.FinanceJournals
    WHERE CompanyId = @CompanyId
      AND Number LIKE CONCAT('TAD-', @SourceFiscalPeriodId, '-%')
)
    THROW 51103, 'A journal number collision exists for this Tadbir fiscal period.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    SELECT
        r.SourceKey,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Id')) AS SourceTransactionId,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.SanadNo')) AS SourceSanadNo,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Type')) AS SourceType,
        CASE
            WHEN JSON_VALUE(r.PayloadJson, '$.TDate') LIKE '/Date(%)/'
            THEN CONVERT(date, DATEADD(SECOND,
                TRY_CONVERT(int, TRY_CONVERT(bigint, SUBSTRING(
                    JSON_VALUE(r.PayloadJson, '$.TDate'),
                    7,
                    LEN(JSON_VALUE(r.PayloadJson, '$.TDate')) - 8
                )) / 1000),
                CONVERT(datetime2, '19700101', 112)))
            ELSE NULL
        END AS SourceDate,
        LEFT(COALESCE(NULLIF(JSON_VALUE(r.PayloadJson, '$.TDesc'), ''),
            CONCAT(N'O3U+O_ U^OO±O_O'O_U╪ OO² OªO_O"UOO± O'U.OO±U╪ ', JSON_VALUE(r.PayloadJson, '$.SanadNo'))), 500) AS Description,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Committed')) AS SourceCommitted,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Balanced')) AS SourceBalanced,
        r.RowSha256 AS SourcePayloadSha256
    INTO #Transactions
    FROM dbo.FinanceTadbirImportRows r
    WHERE r.CompanyId = @CompanyId
      AND r.BatchId = @BatchId
      AND r.SourceTable = '__Transaction__'
      AND r.SourceFiscalPeriodId = @SourceFiscalPeriodId
      AND TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Id')) > 0;

    IF NOT EXISTS (SELECT 1 FROM #Transactions)
        THROW 51104, 'No source journal documents were found for this fiscal period.', 1;

    SELECT
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Id')) AS SourceArticleId,
        TRY_CONVERT(int, r.ParentSourceKey) AS SourceTransactionId,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.ANo')) AS SourceLineNumber,
        JSON_VALUE(r.PayloadJson, '$.AccountId') AS SourceAccountCode,
        TRY_CONVERT(decimal(28,6), JSON_VALUE(r.PayloadJson, '$.Debit')) AS OriginalDebit,
        TRY_CONVERT(decimal(28,6), JSON_VALUE(r.PayloadJson, '$.Credit')) AS OriginalCredit,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.FAccId')) AS SourceDetailAccountId,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.CostCenter')) AS SourceCostCenterCode,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Project')) AS SourceProjectCode,
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.CurrencyId')) AS SourceCurrencyId,
        TRY_CONVERT(decimal(28,6), JSON_VALUE(r.PayloadJson, '$.CurrencyVal')) AS SourceCurrencyValue,
        LEFT(COALESCE(NULLIF(JSON_VALUE(r.PayloadJson, '$.ADesc'), ''),
            NULLIF(JSON_VALUE(r.PayloadJson, '$.AEDesc'), '')), 500) AS Description,
        r.RowSha256 AS SourcePayloadSha256
    INTO #RawArticles
    FROM dbo.FinanceTadbirImportRows r
    WHERE r.CompanyId = @CompanyId
      AND r.BatchId = @BatchId
      AND r.SourceTable = '__Article__'
      AND r.SourceFiscalPeriodId = @SourceFiscalPeriodId
      AND TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Id')) > 0;

    SELECT
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Id')) AS SourceDetailAccountId,
        LEFT(NULLIF(JSON_VALUE(r.PayloadJson, '$.Name'), ''), 200) AS CounterpartyName
    INTO #DetailAccounts
    FROM dbo.FinanceTadbirImportRows r
    WHERE r.CompanyId = @CompanyId
      AND r.BatchId = @BatchId
      AND r.SourceTable = '__DetailAcc__'
      AND r.SourceFiscalPeriodId = @SourceFiscalPeriodId
      AND TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Id')) > 0;

    SELECT
        TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Id')) AS SourceCurrencyId,
        TRY_CONVERT(decimal(19,8), JSON_VALUE(r.PayloadJson, '$.Rate')) AS SourceRate
    INTO #Currencies
    FROM dbo.FinanceTadbirImportRows r
    WHERE r.CompanyId = @CompanyId
      AND r.BatchId = @BatchId
      AND r.SourceTable = '__Currency__'
      AND TRY_CONVERT(int, JSON_VALUE(r.PayloadJson, '$.Id')) >= 0;

    SELECT
        a.*,
        mapping.PortalAccountId AS AccountId,
        mapping.RequiresReview AS AccountMappingRequiresReview,
        account.IsPosting AS AccountIsPosting,
        costCenter.Id AS CostCenterId,
        detail.CounterpartyName,
        CASE a.SourceCurrencyId WHEN 0 THEN 'IRR' WHEN 1 THEN 'USD' ELSE 'XXX' END AS CurrencyCode,
        CASE
            WHEN a.SourceCurrencyId = 0 THEN CONVERT(decimal(19,8), 1)
            ELSE COALESCE(currency.SourceRate, 0)
        END AS ExchangeRate,
        CASE
            WHEN a.SourceCurrencyId = 0 THEN ROUND(COALESCE(a.OriginalDebit, 0), 4)
            WHEN COALESCE(a.OriginalDebit, 0) > 0 THEN ROUND(ABS(COALESCE(a.SourceCurrencyValue, 0)), 4)
            ELSE CONVERT(decimal(19,4), 0)
        END AS ForeignDebit,
        CASE
            WHEN a.SourceCurrencyId = 0 THEN ROUND(COALESCE(a.OriginalCredit, 0), 4)
            WHEN COALESCE(a.OriginalCredit, 0) > 0 THEN ROUND(ABS(COALESCE(a.SourceCurrencyValue, 0)), 4)
            ELSE CONVERT(decimal(19,4), 0)
        END AS ForeignCredit,
        CONVERT(bit, CASE
            WHEN COALESCE(a.OriginalDebit, -1) < 0 OR COALESCE(a.OriginalCredit, -1) < 0 THEN 0
            WHEN COALESCE(a.OriginalDebit, 0) > 0 AND COALESCE(a.OriginalCredit, 0) > 0 THEN 0
            WHEN COALESCE(a.OriginalDebit, 0) = 0 AND COALESCE(a.OriginalCredit, 0) = 0 THEN 0
            WHEN mapping.PortalAccountId IS NULL THEN 0
            WHEN COALESCE(a.SourceCostCenterCode, 0) > 0 AND costCenter.Id IS NULL THEN 0
            WHEN a.SourceCurrencyId NOT IN (0,1) OR a.SourceCurrencyId IS NULL THEN 0
            WHEN a.SourceCurrencyId = 1 AND (COALESCE(currency.SourceRate, 0) <= 0 OR COALESCE(a.SourceCurrencyValue, 0) = 0) THEN 0
            ELSE 1 END) AS IsImportable,
        CONVERT(bit, CASE
            WHEN COALESCE(a.OriginalDebit, 0) <> ROUND(COALESCE(a.OriginalDebit, 0), 4)
              OR COALESCE(a.OriginalCredit, 0) <> ROUND(COALESCE(a.OriginalCredit, 0), 4)
              OR (a.SourceCurrencyId = 1 AND COALESCE(a.SourceCurrencyValue, 0) <> ROUND(COALESCE(a.SourceCurrencyValue, 0), 4))
            THEN 1 ELSE 0 END) AS PrecisionLoss,
        CONVERT(bit, CASE
            WHEN COALESCE(mapping.RequiresReview, 0) = 1 OR COALESCE(account.IsPosting, 0) = 0
            THEN 1 ELSE 0 END) AS AccountNeedsReview,
        CONVERT(bit, CASE WHEN COALESCE(a.SourceCostCenterCode, 0) > 0 AND costCenter.Id IS NULL THEN 1 ELSE 0 END) AS CostCenterNeedsReview,
        CONVERT(bit, CASE WHEN a.SourceCurrencyId NOT IN (0,1) OR a.SourceCurrencyId IS NULL OR (a.SourceCurrencyId = 1 AND COALESCE(currency.SourceRate,0) <= 0) THEN 1 ELSE 0 END) AS CurrencyNeedsReview,
        ROW_NUMBER() OVER (PARTITION BY a.SourceTransactionId ORDER BY a.SourceLineNumber, a.SourceArticleId) AS PortalLineNumber
    INTO #MappedLines
    FROM #RawArticles a
    LEFT JOIN dbo.FinanceTadbirAccountMappings mapping
        ON mapping.CompanyId = @CompanyId
       AND mapping.SourceFiscalPeriodId = @SourceFiscalPeriodId
       AND mapping.SourceAccountCode = a.SourceAccountCode
    LEFT JOIN dbo.FinanceAccounts account
        ON account.CompanyId = @CompanyId
       AND account.Id = mapping.PortalAccountId
    LEFT JOIN dbo.FinanceCostCenters costCenter
        ON costCenter.CompanyId = @CompanyId
       AND costCenter.Code = CONVERT(varchar(32), COALESCE(a.SourceCostCenterCode, 0))
    LEFT JOIN #DetailAccounts detail
        ON detail.SourceDetailAccountId = a.SourceDetailAccountId
    LEFT JOIN #Currencies currency
        ON currency.SourceCurrencyId = a.SourceCurrencyId;

    SELECT
        t.SourceKey,
        t.SourceTransactionId,
        t.SourceSanadNo,
        t.SourceType,
        t.SourceDate,
        t.Description,
        t.SourceCommitted,
        t.SourceBalanced,
        t.SourcePayloadSha256,
        COUNT(m.SourceArticleId) AS SourceLineCount,
        COALESCE(SUM(CASE WHEN m.IsImportable = 1 THEN 1 ELSE 0 END), 0) AS ImportedLineCount,
        COALESCE(SUM(CASE WHEN m.IsImportable = 0 THEN 1 ELSE 0 END), 0) AS OmittedLineCount,
        ROUND(COALESCE(SUM(m.OriginalDebit), 0), 4) AS SourceDebit,
        ROUND(COALESCE(SUM(m.OriginalCredit), 0), 4) AS SourceCredit,
        COALESCE(SUM(CASE WHEN m.PrecisionLoss = 1 THEN 1 ELSE 0 END), 0) AS PrecisionLossCount,
        COALESCE(SUM(CASE WHEN m.AccountNeedsReview = 1 THEN 1 ELSE 0 END), 0) AS AccountReviewCount,
        COALESCE(SUM(CASE WHEN m.CostCenterNeedsReview = 1 THEN 1 ELSE 0 END), 0) AS CostCenterReviewCount,
        COALESCE(SUM(CASE WHEN m.CurrencyNeedsReview = 1 THEN 1 ELSE 0 END), 0) AS CurrencyReviewCount,
        COALESCE(SUM(CASE WHEN m.IsImportable = 1 THEN ROUND(COALESCE(m.OriginalDebit, 0), 4) ELSE 0 END), 0) AS ImportedDebit,
        COALESCE(SUM(CASE WHEN m.IsImportable = 1 THEN ROUND(COALESCE(m.OriginalCredit, 0), 4) ELSE 0 END), 0) AS ImportedCredit,
        CONVERT(bit, CASE
            WHEN t.SourceDate IS NOT NULL AND t.SourceDate BETWEEN @PeriodStart AND @PeriodEnd THEN 1
            ELSE 0 END) AS DateValid
    INTO #Quality
    FROM #Transactions t
    LEFT JOIN #MappedLines m ON m.SourceTransactionId = t.SourceTransactionId
    GROUP BY
        t.SourceKey, t.SourceTransactionId, t.SourceSanadNo, t.SourceType,
        t.SourceDate, t.Description, t.SourceCommitted, t.SourceBalanced,
        t.SourcePayloadSha256;

    ALTER TABLE #Quality ADD HasReview bit NULL, ReviewReason nvarchar(1000) NULL;

    UPDATE q
       SET HasReview = CASE
            WHEN q.SourceCommitted <> 1 OR q.SourceBalanced <> 1
              OR q.SourceLineCount < 2
              OR q.ImportedLineCount <> q.SourceLineCount
              OR ABS(q.SourceDebit - q.SourceCredit) > 0.01
              OR q.PrecisionLossCount > 0
              OR q.AccountReviewCount > 0
              OR q.CostCenterReviewCount > 0
              OR q.CurrencyReviewCount > 0
              OR q.DateValid = 0
            THEN 1 ELSE 0 END,
           ReviewReason = CONCAT_WS('|',
                CASE WHEN q.SourceCommitted <> 1 THEN 'SOURCE_NOT_COMMITTED' END,
                CASE WHEN q.SourceBalanced <> 1 OR ABS(q.SourceDebit - q.SourceCredit) > 0.01 THEN 'SOURCE_UNBALANCED' END,
                CASE WHEN q.SourceLineCount = 0 THEN 'NO_SOURCE_LINES' END,
                CASE WHEN q.SourceLineCount > 0 AND q.ImportedLineCount <> q.SourceLineCount THEN 'OMITTED_LINES' END,
                CASE WHEN q.PrecisionLossCount > 0 THEN 'PRECISION_ROUNDED_TO_4_DECIMALS' END,
                CASE WHEN q.AccountReviewCount > 0 THEN 'ACCOUNT_MAPPING_REVIEW' END,
                CASE WHEN q.CostCenterReviewCount > 0 THEN 'COST_CENTER_MAPPING_REVIEW' END,
                CASE WHEN q.CurrencyReviewCount > 0 THEN 'CURRENCY_MAPPING_REVIEW' END,
                CASE WHEN q.DateValid = 0 THEN 'DATE_OUTSIDE_FISCAL_PERIOD' END)
    FROM #Quality q;

    CREATE TABLE #JournalMap
    (
        SourceTransactionId int NOT NULL PRIMARY KEY,
        JournalId int NOT NULL
    );

    MERGE dbo.FinanceJournals AS target
    USING
    (
        SELECT
            q.SourceTransactionId,
            q.SourceSanadNo,
            COALESCE(q.SourceDate, @PeriodStart) AS JournalDate,
            q.Description,
            q.HasReview,
            q.ImportedDebit,
            q.ImportedCredit
        FROM #Quality q
        WHERE q.ImportedLineCount >= 2
    ) AS source
    ON 1 = 0
    WHEN NOT MATCHED THEN
        INSERT
        (
            CompanyId, Number, JournalDate, FiscalPeriodId, Status, Description,
            SourceModule, SourceDocumentType, SourceDocumentId,
            CreatedByUserId, CreatedAtUtc,
            SubmittedByUserId, SubmittedAtUtc,
            PostedByUserId, PostedAtUtc,
            TotalDebit, TotalCredit
        )
        VALUES
        (
            @CompanyId,
            CONCAT('TAD-', @SourceFiscalPeriodId, '-', source.SourceSanadNo),
            source.JournalDate,
            @PortalPeriodId,
            CASE WHEN source.HasReview = 0 THEN 4 ELSE 1 END,
            LEFT(COALESCE(NULLIF(source.Description, ''),
                CONCAT(N'O3U+O_ U^OO±O_O'O_U╪ OO² OªO_O"UOO± O'U.OO±U╪ ', source.SourceSanadNo)), 500),
            'Tadbir',
            'TadbirTransaction',
            CONCAT(@SourceFiscalPeriodId, ':', source.SourceTransactionId),
            @UserId,
            @Now,
            CASE WHEN source.HasReview = 0 THEN @UserId ELSE NULL END,
            CASE WHEN source.HasReview = 0 THEN @Now ELSE NULL END,
            CASE WHEN source.HasReview = 0 THEN 'system:tadbir-historical-import' ELSE NULL END,
            CASE WHEN source.HasReview = 0 THEN @Now ELSE NULL END,
            ROUND(source.ImportedDebit, 4),
            ROUND(source.ImportedCredit, 4)
        )
    OUTPUT source.SourceTransactionId, inserted.Id
    INTO #JournalMap(SourceTransactionId, JournalId);

    CREATE TABLE #LineMap
    (
        SourceTransactionId int NOT NULL,
        SourceArticleId int NOT NULL,
        JournalLineId bigint NOT NULL,
        CONSTRAINT PK_LineMap PRIMARY KEY (SourceTransactionId, SourceArticleId)
    );

    MERGE dbo.FinanceJournalLines AS target
    USING
    (
        SELECT
            m.SourceTransactionId,
            m.SourceArticleId,
            jm.JournalId,
            m.PortalLineNumber,
            m.AccountId,
            m.Description,
            ROUND(m.OriginalDebit, 4) AS Debit,
            ROUND(m.OriginalCredit, 4) AS Credit,
            m.CurrencyCode,
            m.ExchangeRate,
            m.ForeignDebit,
            m.ForeignCredit,
            m.CostCenterId,
            m.SourceDetailAccountId,
            m.CounterpartyName
        FROM #MappedLines m
        INNER JOIN #JournalMap jm ON jm.SourceTransactionId = m.SourceTransactionId
        WHERE m.IsImportable = 1
    ) AS source
    ON 1 = 0
    WHEN NOT MATCHED THEN
        INSERT
        (
            CompanyId, JournalId, LineNumber, AccountId, Description,
            Debit, Credit, CurrencyCode, ExchangeRate, ForeignDebit, ForeignCredit,
            CostCenterId, ProjectId, CounterpartyCode, CounterpartyName, DueDate
        )
        VALUES
        (
            @CompanyId, source.JournalId, source.PortalLineNumber, source.AccountId,
            LEFT(source.Description, 500), source.Debit, source.Credit,
            source.CurrencyCode, COALESCE(NULLIF(source.ExchangeRate, 0), 1),
            source.ForeignDebit, source.ForeignCredit, source.CostCenterId,
            NULL,
            CASE WHEN COALESCE(source.SourceDetailAccountId, 0) > 0
                THEN CONVERT(varchar(80), source.SourceDetailAccountId) ELSE NULL END,
            source.CounterpartyName,
            NULL
        )
    OUTPUT source.SourceTransactionId, source.SourceArticleId, inserted.Id
    INTO #LineMap(SourceTransactionId, SourceArticleId, JournalLineId);

    INSERT INTO dbo.FinanceTadbirJournalImports
    (
        CompanyId, SourceFiscalPeriodId, SourceTransactionId, SourceSanadNo,
        SourceDate, SourceLineCount, ImportedLineCount, OmittedLineCount,
        SourceDebit, SourceCredit, Difference, Status, JournalId, ReviewReason,
        SourcePayloadSha256, ImportedByUserId, ImportedAtUtc
    )
    SELECT
        @CompanyId,
        @SourceFiscalPeriodId,
        q.SourceTransactionId,
        q.SourceSanadNo,
        q.SourceDate,
        q.SourceLineCount,
        q.ImportedLineCount,
        q.OmittedLineCount,
        q.SourceDebit,
        q.SourceCredit,
        ROUND(q.SourceDebit - q.SourceCredit, 4),
        CASE WHEN q.SourceCommitted <> 1 THEN 3
             WHEN q.HasReview = 1 THEN 2 ELSE 1 END,
        jm.JournalId,
        q.ReviewReason,
        q.SourcePayloadSha256,
        @UserId,
        @Now
    FROM #Quality q
    LEFT JOIN #JournalMap jm ON jm.SourceTransactionId = q.SourceTransactionId;

    INSERT INTO dbo.FinanceTadbirJournalLineImports
    (
        CompanyId, JournalLineId, SourceFiscalPeriodId, SourceTransactionId, SourceArticleId,
        SourceDetailAccountId, SourceCostCenterCode, SourceProjectCode,
        SourceCurrencyId, SourceCurrencyValue, OriginalDebit, OriginalCredit,
        NormalizationNote, SourcePayloadSha256
    )
    SELECT
        @CompanyId,
        lm.JournalLineId,
        @SourceFiscalPeriodId,
        m.SourceTransactionId,
        m.SourceArticleId,
        COALESCE(m.SourceDetailAccountId, 0),
        COALESCE(m.SourceCostCenterCode, 0),
        COALESCE(m.SourceProjectCode, 0),
        COALESCE(m.SourceCurrencyId, 0),
        COALESCE(m.SourceCurrencyValue, 0),
        COALESCE(m.OriginalDebit, 0),
        COALESCE(m.OriginalCredit, 0),
        CASE
            WHEN m.IsImportable = 0 THEN CONCAT_WS('|',
                CASE WHEN COALESCE(m.OriginalDebit, 0) < 0 OR COALESCE(m.OriginalCredit, 0) < 0 THEN 'INVALID_NEGATIVE_AMOUNT' END,
                CASE WHEN COALESCE(m.OriginalDebit, 0) > 0 AND COALESCE(m.OriginalCredit, 0) > 0 THEN 'BOTH_SIDES_AMOUNT' END,
                CASE WHEN COALESCE(m.OriginalDebit, 0) = 0 AND COALESCE(m.OriginalCredit, 0) = 0 THEN 'ZERO_AMOUNT' END,
                CASE WHEN m.AccountId IS NULL THEN 'ACCOUNT_MAPPING_MISSING' END,
                CASE WHEN m.CostCenterNeedsReview = 1 THEN 'COST_CENTER_MAPPING_MISSING' END,
                CASE WHEN m.CurrencyNeedsReview = 1 THEN 'CURRENCY_MAPPING_MISSING' END)
            ELSE CONCAT_WS('|',
                CASE WHEN m.PrecisionLoss = 1 THEN 'ROUNDED_TO_4_DECIMALS;ORIGINAL_PRESERVED' END,
                CASE WHEN m.AccountNeedsReview = 1 THEN 'ACCOUNT_MAPPING_REVIEW' END,
                CASE WHEN m.CostCenterNeedsReview = 1 THEN 'COST_CENTER_MAPPING_REVIEW' END,
                CASE WHEN m.CurrencyNeedsReview = 1 THEN 'CURRENCY_MAPPING_REVIEW' END)
        END,
        m.SourcePayloadSha256
    FROM #MappedLines m
    LEFT JOIN #LineMap lm ON lm.SourceTransactionId = m.SourceTransactionId AND lm.SourceArticleId = m.SourceArticleId;

    INSERT INTO dbo.FinanceAuditEvents
    (
        CompanyId, EntityType, EntityId, ActionKey, PreviousValue, NewValue, UserId, OccurredAtUtc
    )
    SELECT
        @CompanyId,
        'FinanceJournal',
        CONVERT(nvarchar(80), jm.JournalId),
        'TadbirImport',
        NULL,
        CONCAT('SourceFiscalPeriodId=', @SourceFiscalPeriodId,
            ';SourceTransactionId=', q.SourceTransactionId,
            ';Status=', CASE WHEN q.HasReview = 0 THEN 'Posted' ELSE 'NeedsReview' END,
            ';Lines=', q.ImportedLineCount,
            ';Debit=', q.ImportedDebit,
            ';Credit=', q.ImportedCredit),
        @UserId,
        @Now
    FROM #Quality q
    INNER JOIN #JournalMap jm ON jm.SourceTransactionId = q.SourceTransactionId;

    SET @DocumentCount = (SELECT COUNT(*) FROM #Quality);
    SET @PostedCount = (SELECT COUNT(*) FROM #Quality WHERE HasReview = 0);
    SET @ReviewCount = (SELECT COUNT(*) FROM #Quality WHERE HasReview = 1);
    SET @ImportedLineCount = (SELECT COUNT(*) FROM #MappedLines WHERE IsImportable = 1);
    SET @OmittedLineCount = (SELECT COUNT(*) FROM #MappedLines WHERE IsImportable = 0);

    INSERT INTO dbo.FinanceAuditEvents
    (
        CompanyId, EntityType, EntityId, ActionKey, PreviousValue, NewValue, UserId, OccurredAtUtc
    )
    VALUES
    (
        @CompanyId,
        'FinanceTadbirImport',
        CONCAT('FiscalPeriod:', @SourceFiscalPeriodId),
        'FiscalPeriodImported',
        NULL,
        CONCAT('Documents=', @DocumentCount, ';Posted=', @PostedCount,
            ';NeedsReview=', @ReviewCount, ';ImportedLines=', @ImportedLineCount,
            ';OmittedLines=', @OmittedLineCount),
        @UserId,
        @Now
    );

    COMMIT TRANSACTION;

    SELECT
        @SourceFiscalPeriodId AS SourceFiscalPeriodId,
        @PortalPeriodId AS PortalFiscalPeriodId,
        @DocumentCount AS SourceDocuments,
        @PostedCount AS PostedDocuments,
        @ReviewCount AS DocumentsNeedingReview,
        @ImportedLineCount AS ImportedLines,
        @OmittedLineCount AS OmittedLines;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;






