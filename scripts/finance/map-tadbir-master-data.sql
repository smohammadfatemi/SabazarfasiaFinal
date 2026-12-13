SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @CompanyId int = 1;
DECLARE @BatchId int = 3;
DECLARE @CurrentSourcePeriod int = 21;

IF NOT EXISTS (SELECT 1 FROM dbo.FinanceTadbirImportBatches WHERE Id=@BatchId AND CompanyId=@CompanyId AND Status=N'Completed')
    THROW 51001, 'Completed Tadbir snapshot batch was not found.', 1;

IF EXISTS (SELECT 1 FROM dbo.FinanceAccounts WHERE CompanyId=@CompanyId)
    THROW 51002, 'Finance chart of accounts already contains data; refusing duplicate master import.', 1;
IF EXISTS (SELECT 1 FROM dbo.FinanceFiscalPeriods WHERE CompanyId=@CompanyId)
    THROW 51003, 'Finance fiscal periods already contain data; refusing duplicate period import.', 1;
IF EXISTS (SELECT 1 FROM dbo.FinanceCostCenters WHERE CompanyId=@CompanyId)
    THROW 51004, 'Finance cost centers already contain data; refusing duplicate cost-center import.', 1;

BEGIN TRANSACTION;

;WITH P AS
(
    SELECT
        TRY_CONVERT(int, JSON_VALUE(PayloadJson,'$.Id')) AS SourcePeriodId,
        JSON_VALUE(PayloadJson,'$.StartDate') AS StartJson,
        JSON_VALUE(PayloadJson,'$.EndDate') AS EndJson
    FROM dbo.FinanceTadbirImportRows
    WHERE CompanyId=@CompanyId AND BatchId=@BatchId AND SourceTable=N'__FiscalPeriod__'
),
D AS
(
    SELECT
        SourcePeriodId,
        CONVERT(date, DATEADD(MILLISECOND, CONVERT(int, TRY_CONVERT(bigint, SUBSTRING(StartJson,7,LEN(StartJson)-8)) % 86400000),
            DATEADD(DAY, CONVERT(int, TRY_CONVERT(bigint, SUBSTRING(StartJson,7,LEN(StartJson)-8)) / 86400000), CONVERT(datetime2,'19700101')))) AS StartDate,
        CONVERT(date, DATEADD(MILLISECOND, CONVERT(int, TRY_CONVERT(bigint, SUBSTRING(EndJson,7,LEN(EndJson)-8)) % 86400000),
            DATEADD(DAY, CONVERT(int, TRY_CONVERT(bigint, SUBSTRING(EndJson,7,LEN(EndJson)-8)) / 86400000), CONVERT(datetime2,'19700101')))) AS EndDate
    FROM P
    WHERE SourcePeriodId > 0
)
INSERT dbo.FinanceFiscalPeriods(CompanyId,Code,Name,StartDate,EndDate,Status,CreatedAtUtc,ClosedAtUtc,ClosedByUserId)
SELECT
    @CompanyId,
    N'TAD-' + CONVERT(nvarchar(10),SourcePeriodId),
    CASE SourcePeriodId
        WHEN 11 THEN N'سال مالی ۱۳۹۵'
        WHEN 15 THEN N'سال مالی ۱۳۹۹'
        WHEN 16 THEN N'سال مالی ۱۴۰۰'
        WHEN 17 THEN N'سال مالی ۱۴۰۱'
        WHEN 18 THEN N'سال مالی ۱۴۰۲'
        WHEN 19 THEN N'سال مالی ۱۴۰۳'
        WHEN 20 THEN N'سال مالی ۱۴۰۴'
        WHEN 21 THEN N'سال مالی ۱۴۰۵'
        ELSE N'سال مالی مبدأ ' + CONVERT(nvarchar(10),SourcePeriodId)
    END,
    StartDate,EndDate,
    CASE WHEN SourcePeriodId=@CurrentSourcePeriod THEN 1 ELSE 3 END,
    SYSUTCDATETIME(),
    CASE WHEN SourcePeriodId=@CurrentSourcePeriod THEN NULL ELSE SYSUTCDATETIME() END,
    NULL
FROM D
WHERE StartDate IS NOT NULL AND EndDate IS NOT NULL;

;WITH A AS
(
    SELECT
        JSON_VALUE(PayloadJson,'$.FullId') AS AccountCode,
        JSON_VALUE(PayloadJson,'$.Name') AS SourceName,
        JSON_VALUE(PayloadJson,'$.AccDesc') AS SourceDescription,
        JSON_VALUE(PayloadJson,'$.ParentId') AS ParentCode,
        TRY_CONVERT(int,JSON_VALUE(PayloadJson,'$.AccLevel')) AS AccountLevel
    FROM dbo.FinanceTadbirImportRows
    WHERE CompanyId=@CompanyId AND BatchId=@BatchId AND SourceTable=N'__Account__'
      AND SourceFiscalPeriodId=@CurrentSourcePeriod
),
C AS
(
    SELECT *,
        CASE WHEN SourceName IS NULL OR LTRIM(RTRIM(SourceName))=N''
                   OR SourceName LIKE N'%?%' OR SourceName LIKE N'%±%' OR SourceName LIKE N'%ƒ%'
                   OR SourceName LIKE N'%‰%' OR SourceName LIKE N'%…%' OR SourceName LIKE N'%‚%'
             THEN N'حساب ' + AccountCode ELSE SourceName END AS DisplayName,
        CASE LEFT(AccountCode,1)
            WHEN N'1' THEN 1 WHEN N'2' THEN 2 WHEN N'3' THEN 3 WHEN N'4' THEN 4
            WHEN N'5' THEN 6 WHEN N'6' THEN 5 ELSE 7 END AS AccountType,
        CASE LEFT(AccountCode,1)
            WHEN N'2' THEN 2 WHEN N'3' THEN 2 WHEN N'4' THEN 2 ELSE 1 END AS Nature
    FROM A
    WHERE AccountCode IS NOT NULL AND AccountCode<>N'0' AND AccountLevel BETWEEN 1 AND 3
)
INSERT dbo.FinanceAccounts
(CompanyId,Code,Name,Level,AccountType,Nature,ParentAccountId,IsPosting,IsActive,CurrencyCode,Description,CreatedAtUtc)
SELECT
    @CompanyId,AccountCode,DisplayName,AccountLevel,AccountType,Nature,NULL,
    CASE WHEN AccountLevel=3 THEN 1 ELSE 0 END,1,NULL,
    CASE WHEN DisplayName<>SourceName THEN N'نام مبدأ نیازمند بازبینی؛ متن اصلی در آرشیو انتقالی محفوظ است. ' + ISNULL(SourceDescription,N'')
         ELSE NULLIF(SourceDescription,N'') END,
    SYSUTCDATETIME()
FROM C;

UPDATE child
SET ParentAccountId = parent.Id
FROM dbo.FinanceAccounts child
JOIN dbo.FinanceTadbirImportRows sourceChild
  ON sourceChild.CompanyId=@CompanyId AND sourceChild.BatchId=@BatchId
 AND sourceChild.SourceTable=N'__Account__'
 AND sourceChild.SourceFiscalPeriodId=@CurrentSourcePeriod
 AND JSON_VALUE(sourceChild.PayloadJson,'$.FullId')=child.Code
JOIN dbo.FinanceAccounts parent
  ON parent.CompanyId=child.CompanyId
 AND parent.Code=JSON_VALUE(sourceChild.PayloadJson,'$.ParentId')
WHERE child.CompanyId=@CompanyId;

;WITH C AS
(
    SELECT
        JSON_VALUE(PayloadJson,'$.CCCode') AS CenterCode,
        JSON_VALUE(PayloadJson,'$.Name') AS SourceName
    FROM dbo.FinanceTadbirImportRows
    WHERE CompanyId=@CompanyId AND BatchId=@BatchId AND SourceTable=N'__CostCenter__'
      AND SourceFiscalPeriodId=@CurrentSourcePeriod
)
INSERT dbo.FinanceCostCenters(CompanyId,Code,Name,ParentCostCenterId,IsActive,ManagerUserId)
SELECT
    @CompanyId,CenterCode,
    CASE WHEN SourceName IS NULL OR LTRIM(RTRIM(SourceName))=N'' OR SourceName LIKE N'%?%' OR SourceName LIKE N'%±%' OR SourceName LIKE N'%ƒ%'
         THEN N'مرکز هزینه ' + CenterCode ELSE SourceName END,
    NULL,1,NULL
FROM C
WHERE CenterCode IS NOT NULL AND CenterCode<>N'0';

COMMIT TRANSACTION;

SELECT 'FiscalPeriods' AS Entity,COUNT(*) AS ImportedCount FROM dbo.FinanceFiscalPeriods WHERE CompanyId=@CompanyId
UNION ALL SELECT 'Accounts',COUNT(*) FROM dbo.FinanceAccounts WHERE CompanyId=@CompanyId
UNION ALL SELECT 'PostingAccounts',COUNT(*) FROM dbo.FinanceAccounts WHERE CompanyId=@CompanyId AND IsPosting=1
UNION ALL SELECT 'CostCenters',COUNT(*) FROM dbo.FinanceCostCenters WHERE CompanyId=@CompanyId;
