/*
  One-time historical Tadbir ledger import.
  Run from Portal server against SabaWorkPortal.
  Default @Execute=0 performs a full transactional dry-run and ROLLBACK.
  Set @Execute=1 only after reviewing the dry-run summary.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @CompanyId int = 1;
DECLARE @BatchId int = 3;
DECLARE @Execute bit = 0;
DECLARE @Actor nvarchar(450) = N'system:tadbir-import';

IF NOT EXISTS (SELECT 1 FROM dbo.FinanceTadbirImportBatches WHERE Id=@BatchId AND CompanyId=@CompanyId AND Status=N'Completed' AND IsReadOnlyArchive=1)
    THROW 51100, 'Completed read-only Tadbir snapshot batch not found.', 1;
IF EXISTS (SELECT 1 FROM dbo.FinanceTadbirJournalImports WHERE CompanyId=@CompanyId)
    THROW 51101, 'Tadbir journal import already exists for this company; refusing duplicate execution.', 1;
IF EXISTS (SELECT 1 FROM dbo.FinanceJournals WHERE CompanyId=@CompanyId AND SourceModule=N'TadbirImport')
    THROW 51102, 'TadbirImport journals already exist; refusing duplicate execution.', 1;
IF EXISTS (SELECT 1 FROM dbo.FinanceTadbirAccountMappings WHERE CompanyId=@CompanyId)
    THROW 51103, 'Tadbir account mappings already exist; refusing duplicate execution.', 1;

BEGIN TRY
BEGIN TRANSACTION;

CREATE TABLE #SourceTransactions
(
    SourceTransactionId int NOT NULL PRIMARY KEY,
    SourceFiscalPeriodId int NOT NULL,
    SourceSanadNo int NOT NULL,
    JournalDate date NULL,
    Description nvarchar(1000) NULL,
    PayloadJson nvarchar(max) NOT NULL,
    SourceLineCount int NOT NULL
);

INSERT #SourceTransactions
SELECT
    TRY_CONVERT(int,JSON_VALUE(t.PayloadJson,'$.Id')),
    TRY_CONVERT(int,JSON_VALUE(t.PayloadJson,'$.FPId')),
    TRY_CONVERT(int,JSON_VALUE(t.PayloadJson,'$.SanadNo')),
    CASE WHEN TRY_CONVERT(bigint,SUBSTRING(JSON_VALUE(t.PayloadJson,'$.TDate'),7,LEN(JSON_VALUE(t.PayloadJson,'$.TDate'))-8)) IS NULL THEN NULL
         ELSE CONVERT(date,DATEADD(MILLISECOND,
              CONVERT(int,TRY_CONVERT(bigint,SUBSTRING(JSON_VALUE(t.PayloadJson,'$.TDate'),7,LEN(JSON_VALUE(t.PayloadJson,'$.TDate'))-8)) % 86400000),
              DATEADD(DAY,CONVERT(int,TRY_CONVERT(bigint,SUBSTRING(JSON_VALUE(t.PayloadJson,'$.TDate'),7,LEN(JSON_VALUE(t.PayloadJson,'$.TDate'))-8)) / 86400000),CONVERT(datetime2,'19700101'))))
    END,
    JSON_VALUE(t.PayloadJson,'$.TDesc'),
    t.PayloadJson,
    (SELECT COUNT(*) FROM dbo.FinanceTadbirImportRows a
      WHERE a.CompanyId=@CompanyId AND a.BatchId=@BatchId AND a.SourceTable=N'__Article__'
        AND TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.TransId'))=TRY_CONVERT(int,JSON_VALUE(t.PayloadJson,'$.Id')))
FROM dbo.FinanceTadbirImportRows t
WHERE t.CompanyId=@CompanyId AND t.BatchId=@BatchId AND t.SourceTable=N'__Transaction__'
  AND TRY_CONVERT(int,JSON_VALUE(t.PayloadJson,'$.FPId')) BETWEEN 15 AND 20
  AND TRY_CONVERT(int,JSON_VALUE(t.PayloadJson,'$.Committed'))=1
  AND TRY_CONVERT(int,JSON_VALUE(t.PayloadJson,'$.Balanced'))=1;

IF (SELECT COUNT(*) FROM #SourceTransactions WHERE SourceLineCount>0) <> 2514
    THROW 51104, 'Unexpected eligible source journal count; review snapshot controls before import.', 1;
IF EXISTS (SELECT 1 FROM #SourceTransactions WHERE SourceLineCount>0 AND JournalDate IS NULL)
    THROW 51105, 'A committed source journal has no valid date.', 1;
IF EXISTS (SELECT 1 FROM #SourceTransactions WHERE SourceLineCount=0 AND SourceTransactionId<>34112)
    THROW 51106, 'An unexpected empty committed source journal was found.', 1;

CREATE TABLE #SourceArticles
(
    SourceArticleId int NOT NULL,
    SourceTransactionId int NOT NULL,
    SourceFiscalPeriodId int NOT NULL,
    SourceLineNumber int NOT NULL,
    SourceAccountCode nvarchar(64) NOT NULL,
    SourceDebit decimal(28,6) NOT NULL,
    SourceCredit decimal(28,6) NOT NULL,
    Debit decimal(19,4) NOT NULL,
    Credit decimal(19,4) NOT NULL,
    SourceDetailAccountId int NOT NULL,
    SourceCostCenterCode int NOT NULL,
    SourceProjectCode int NOT NULL,
    SourceCurrencyId int NOT NULL,
    SourceCurrencyValue decimal(28,6) NOT NULL,
    Description nvarchar(1000) NULL,
    PayloadJson nvarchar(max) NOT NULL,
    PRIMARY KEY(SourceTransactionId,SourceArticleId)
);

INSERT #SourceArticles
SELECT
    TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.Id')),
    TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.TransId')),
    TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.FPId')),
    ROW_NUMBER() OVER(PARTITION BY TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.TransId'))
                      ORDER BY TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.ANo')),TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.Id'))),
    JSON_VALUE(a.PayloadJson,'$.AccountId'),
    TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Debit')),
    TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Credit')),
    CONVERT(decimal(19,4),CASE WHEN TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Debit'))<0 THEN 0
                              ELSE ROUND(TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Debit')),0) END
          + CASE WHEN TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Credit'))<0
                 THEN ABS(ROUND(TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Credit')),0)) ELSE 0 END),
    CONVERT(decimal(19,4),CASE WHEN TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Credit'))<0 THEN 0
                              ELSE ROUND(TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Credit')),0) END
          + CASE WHEN TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Debit'))<0
                 THEN ABS(ROUND(TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.Debit')),0)) ELSE 0 END),
    COALESCE(TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.FAccId')),0),
    COALESCE(TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.CostCenter')),0),
    COALESCE(TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.Project')),0),
    COALESCE(TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.CurrencyId')),0),
    COALESCE(TRY_CONVERT(decimal(28,6),JSON_VALUE(a.PayloadJson,'$.CurrencyVal')),0),
    JSON_VALUE(a.PayloadJson,'$.ADesc'),
    a.PayloadJson
FROM dbo.FinanceTadbirImportRows a
JOIN #SourceTransactions t ON t.SourceTransactionId=TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.TransId'))
                          AND t.SourceFiscalPeriodId=TRY_CONVERT(int,JSON_VALUE(a.PayloadJson,'$.FPId'))
WHERE a.CompanyId=@CompanyId AND a.BatchId=@BatchId AND a.SourceTable=N'__Article__'
  AND t.SourceLineCount>0;

IF (SELECT COUNT(*) FROM #SourceArticles) <> 314625
    THROW 51107, 'Unexpected eligible article line count; import cancelled.', 1;
IF EXISTS (SELECT 1 FROM #SourceArticles WHERE SourceAccountCode IS NULL OR SourceAccountCode=N'0')
    THROW 51108, 'An eligible journal line has no account code.', 1;
IF EXISTS (SELECT 1 FROM #SourceArticles WHERE Debit=0 AND Credit=0)
    AND (SELECT COUNT(*) FROM #SourceArticles WHERE Debit=0 AND Credit=0) <> 3
    THROW 51109, 'Unexpected number of sub-Rial lines after rounding.', 1;

IF EXISTS
(
    SELECT t.SourceTransactionId
    FROM #SourceTransactions t
    JOIN #SourceArticles a ON a.SourceTransactionId=t.SourceTransactionId
    GROUP BY t.SourceTransactionId
    HAVING SUM(a.Debit)<>SUM(a.Credit)
)
    THROW 51110, 'At least one source journal is not balanced after sign normalization and whole-Rial rounding.', 1;

CREATE TABLE #SourceAccounts
(
    SourceFiscalPeriodId int NOT NULL,
    SourceAccountId int NOT NULL,
    SourceAccountCode nvarchar(64) NOT NULL,
    SourceAccountName nvarchar(200) NOT NULL,
    ParentCode nvarchar(64) NULL,
    SourceLevel smallint NOT NULL,
    SourceCategory smallint NOT NULL
);

INSERT #SourceAccounts
SELECT
    TRY_CONVERT(int,JSON_VALUE(PayloadJson,'$.FPId')),
    TRY_CONVERT(int,JSON_VALUE(PayloadJson,'$.Id')),
    JSON_VALUE(PayloadJson,'$.FullId'),
    LEFT(COALESCE(NULLIF(JSON_VALUE(PayloadJson,'$.Name'),N''),N'حساب '+JSON_VALUE(PayloadJson,'$.FullId')),200),
    NULLIF(JSON_VALUE(PayloadJson,'$.ParentId'),N'0'),
    TRY_CONVERT(smallint,JSON_VALUE(PayloadJson,'$.AccLevel')),
    COALESCE(TRY_CONVERT(smallint,JSON_VALUE(PayloadJson,'$.Category')),0)
FROM dbo.FinanceTadbirImportRows
WHERE CompanyId=@CompanyId AND BatchId=@BatchId AND SourceTable=N'__Account__'
  AND SourceFiscalPeriodId BETWEEN 15 AND 20
  AND TRY_CONVERT(int,JSON_VALUE(PayloadJson,'$.Id'))>0
  AND JSON_VALUE(PayloadJson,'$.FullId') IS NOT NULL
  AND JSON_VALUE(PayloadJson,'$.FullId')<>N'0'
  AND TRY_CONVERT(int,JSON_VALUE(PayloadJson,'$.AccLevel')) BETWEEN 1 AND 3;

IF (SELECT COUNT(*) FROM #SourceAccounts) <> 9578
    THROW 51111, 'Unexpected historical account version count; import cancelled.', 1;

;WITH Canonical AS
(
    SELECT *,ROW_NUMBER() OVER(PARTITION BY SourceAccountCode ORDER BY SourceFiscalPeriodId DESC,SourceAccountId DESC) rn
    FROM #SourceAccounts
)
INSERT dbo.FinanceAccounts
(CompanyId,Code,Name,Level,AccountType,Nature,ParentAccountId,IsPosting,IsActive,CurrencyCode,Description,CreatedAtUtc)
SELECT @CompanyId,c.SourceAccountCode,c.SourceAccountName,c.SourceLevel,
       CASE LEFT(c.SourceAccountCode,1) WHEN N'1' THEN 1 WHEN N'2' THEN 2 WHEN N'3' THEN 3 WHEN N'4' THEN 4 WHEN N'5' THEN 6 WHEN N'6' THEN 5 ELSE 7 END,
       CASE LEFT(c.SourceAccountCode,1) WHEN N'2' THEN 2 WHEN N'3' THEN 2 WHEN N'4' THEN 2 ELSE 1 END,
       NULL,
       CASE WHEN EXISTS(SELECT 1 FROM #SourceArticles a WHERE a.SourceAccountCode=c.SourceAccountCode) THEN 1 ELSE 0 END,
       0,NULL,NULLIF(JSON_VALUE(src.PayloadJson,'$.AccDesc'),N''),SYSUTCDATETIME()
FROM Canonical c
JOIN dbo.FinanceTadbirImportRows src
  ON src.CompanyId=@CompanyId AND src.BatchId=@BatchId AND src.SourceTable=N'__Account__'
 AND TRY_CONVERT(int,JSON_VALUE(src.PayloadJson,'$.FPId'))=c.SourceFiscalPeriodId
 AND TRY_CONVERT(int,JSON_VALUE(src.PayloadJson,'$.Id'))=c.SourceAccountId
WHERE c.rn=1
  AND NOT EXISTS(SELECT 1 FROM dbo.FinanceAccounts x WHERE x.CompanyId=@CompanyId AND x.Code=c.SourceAccountCode);

;WITH Canonical AS
(
    SELECT *,ROW_NUMBER() OVER(PARTITION BY SourceAccountCode ORDER BY SourceFiscalPeriodId DESC,SourceAccountId DESC) rn
    FROM #SourceAccounts
)
UPDATE child SET ParentAccountId=parent.Id
FROM dbo.FinanceAccounts child
JOIN Canonical c ON c.SourceAccountCode=child.Code AND c.rn=1
JOIN dbo.FinanceAccounts parent ON parent.CompanyId=child.CompanyId AND parent.Code=c.ParentCode
WHERE child.CompanyId=@CompanyId AND child.ParentAccountId IS NULL;

UPDATE a SET IsPosting=1,IsActive=1
FROM dbo.FinanceAccounts a
WHERE a.CompanyId=@CompanyId
  AND EXISTS(SELECT 1 FROM #SourceArticles l WHERE l.SourceAccountCode=a.Code);

;WITH NameVariants AS
(
    SELECT SourceAccountCode,COUNT(DISTINCT SourceAccountName) VariantCount
    FROM #SourceAccounts GROUP BY SourceAccountCode
)
INSERT dbo.FinanceTadbirAccountMappings
(CompanyId,FiscalPeriodId,SourceFiscalPeriodId,SourceAccountId,SourceAccountCode,SourceAccountName,
 SourceParentAccountCode,SourceLevel,SourceCategory,PortalAccountId,RequiresReview,ReviewNote,
 CreatedByUserId,CreatedAtUtc)
SELECT @CompanyId,p.Id,s.SourceFiscalPeriodId,s.SourceAccountId,s.SourceAccountCode,s.SourceAccountName,
       s.ParentCode,s.SourceLevel,s.SourceCategory,a.Id,
       CASE WHEN v.VariantCount>1 OR a.Name<>s.SourceAccountName THEN 1 ELSE 0 END,
       CASE WHEN v.VariantCount>1 THEN N'نام این کد در نسخه‌های تاریخی تغییر کرده است؛ نسخه دوره‌ای حفظ شده و تطبیق معنایی نیازمند بازبینی است.'
            WHEN a.Name<>s.SourceAccountName THEN N'نام حساب در نمودار فعلی با نسخه تاریخی متفاوت است؛ کد حساب حفظ شده و بازبینی نام پیشنهاد می‌شود.'
            ELSE NULL END,
       @Actor,SYSUTCDATETIME()
FROM #SourceAccounts s
JOIN dbo.FinanceFiscalPeriods p ON p.CompanyId=@CompanyId AND p.Code=N'TAD-'+CONVERT(nvarchar(10),s.SourceFiscalPeriodId)
JOIN dbo.FinanceAccounts a ON a.CompanyId=@CompanyId AND a.Code=s.SourceAccountCode
JOIN NameVariants v ON v.SourceAccountCode=s.SourceAccountCode;

IF (SELECT COUNT(*) FROM dbo.FinanceTadbirAccountMappings WHERE CompanyId=@CompanyId) <> 9578
    THROW 51112, 'Historical account mappings were not created completely.', 1;

IF EXISTS
(
    SELECT DISTINCT a.SourceCostCenterCode
    FROM #SourceArticles a
    WHERE a.SourceCostCenterCode<>0
      AND NOT EXISTS(SELECT 1 FROM dbo.FinanceCostCenters c WHERE c.CompanyId=@CompanyId AND c.Code=CONVERT(nvarchar(32),a.SourceCostCenterCode))
)
    THROW 51113, 'A referenced Tadbir cost center has no Portal mapping.', 1;

CREATE TABLE #JournalSummary
(
    SourceTransactionId int NOT NULL PRIMARY KEY,
    TotalDebit decimal(19,4) NOT NULL,
    TotalCredit decimal(19,4) NOT NULL,
    ImportedLineCount int NOT NULL,
    OmittedLineCount int NOT NULL
);
INSERT #JournalSummary
SELECT SourceTransactionId,SUM(Debit),SUM(Credit),
       SUM(CASE WHEN Debit<>0 OR Credit<>0 THEN 1 ELSE 0 END),
       SUM(CASE WHEN Debit=0 AND Credit=0 THEN 1 ELSE 0 END)
FROM #SourceArticles GROUP BY SourceTransactionId;

CREATE TABLE #JournalIds
(
    JournalId int NOT NULL PRIMARY KEY,
    SourceTransactionId int NOT NULL UNIQUE,
    SourceFiscalPeriodId int NOT NULL
);

INSERT dbo.FinanceJournals
(CompanyId,Number,JournalDate,FiscalPeriodId,Status,Description,SourceModule,SourceDocumentType,SourceDocumentId,
 CreatedByUserId,CreatedAtUtc,PostedByUserId,PostedAtUtc,TotalDebit,TotalCredit)
OUTPUT INSERTED.Id,CONVERT(int,RIGHT(INSERTED.SourceDocumentId,LEN(INSERTED.SourceDocumentId)-CHARINDEX(N':',INSERTED.SourceDocumentId))),
       CONVERT(int,LEFT(INSERTED.SourceDocumentId,CHARINDEX(N':',INSERTED.SourceDocumentId)-1))
INTO #JournalIds(JournalId,SourceTransactionId,SourceFiscalPeriodId)
SELECT @CompanyId,
       CONCAT(N'TAD-',t.SourceFiscalPeriodId,N'-',t.SourceSanadNo),
       t.JournalDate,p.Id,4,
       LEFT(COALESCE(NULLIF(t.Description,N''),N'سند تدبیر شماره '+CONVERT(nvarchar(20),t.SourceSanadNo)),500),
       N'TadbirImport',N'TadbirTransaction',
       CONCAT(t.SourceFiscalPeriodId,N':',t.SourceTransactionId),
       @Actor,SYSUTCDATETIME(),@Actor,SYSUTCDATETIME(),s.TotalDebit,s.TotalCredit
FROM #SourceTransactions t
JOIN #JournalSummary s ON s.SourceTransactionId=t.SourceTransactionId
JOIN dbo.FinanceFiscalPeriods p ON p.CompanyId=@CompanyId AND p.Code=N'TAD-'+CONVERT(nvarchar(10),t.SourceFiscalPeriodId)
WHERE t.SourceLineCount>0;

CREATE TABLE #LineIds
(
    JournalLineId bigint NOT NULL PRIMARY KEY,
    JournalId int NOT NULL,
    LineNumber int NOT NULL
);
INSERT dbo.FinanceJournalLines
(CompanyId,JournalId,LineNumber,AccountId,Description,Debit,Credit,CurrencyCode,ExchangeRate,ForeignDebit,ForeignCredit,
 CostCenterId,ProjectId,CounterpartyCode,CounterpartyName,DueDate)
OUTPUT INSERTED.Id,INSERTED.JournalId,INSERTED.LineNumber
INTO #LineIds(JournalLineId,JournalId,LineNumber)
SELECT @CompanyId,j.JournalId,a.SourceLineNumber,m.PortalAccountId,LEFT(a.Description,500),a.Debit,a.Credit,
       N'IRR',1,0,0,c.Id,NULL,
       NULLIF(CONCAT(NULLIF(d.T1,N'0'),NULLIF(d.T2,N'0'),NULLIF(d.T3,N'0'),NULLIF(d.T4,N'0'),
                     NULLIF(d.T5,N'0'),NULLIF(d.T6,N'0'),NULLIF(d.T7,N'0'),NULLIF(d.T8,N'0')),N''),
       LEFT(d.Name,200),NULL
FROM #SourceArticles a
JOIN #JournalIds j ON j.SourceTransactionId=a.SourceTransactionId
JOIN dbo.FinanceTadbirAccountMappings m ON m.CompanyId=@CompanyId AND m.SourceFiscalPeriodId=a.SourceFiscalPeriodId AND m.SourceAccountCode=a.SourceAccountCode
LEFT JOIN dbo.FinanceCostCenters c ON c.CompanyId=@CompanyId AND c.Code=CONVERT(nvarchar(32),a.SourceCostCenterCode) AND a.SourceCostCenterCode<>0
LEFT JOIN dbo.FinanceTadbirImportRows drow ON drow.CompanyId=@CompanyId AND drow.BatchId=@BatchId AND drow.SourceTable=N'__DetailAcc__'
 AND TRY_CONVERT(int,JSON_VALUE(drow.PayloadJson,'$.FPId'))=a.SourceFiscalPeriodId
 AND TRY_CONVERT(int,JSON_VALUE(drow.PayloadJson,'$.Id'))=a.SourceDetailAccountId
OUTER APPLY
(
 SELECT JSON_VALUE(drow.PayloadJson,'$.Name') AS Name,
        JSON_VALUE(drow.PayloadJson,'$.T1') AS T1,JSON_VALUE(drow.PayloadJson,'$.T2') AS T2,
        JSON_VALUE(drow.PayloadJson,'$.T3') AS T3,JSON_VALUE(drow.PayloadJson,'$.T4') AS T4,
        JSON_VALUE(drow.PayloadJson,'$.T5') AS T5,JSON_VALUE(drow.PayloadJson,'$.T6') AS T6,
        JSON_VALUE(drow.PayloadJson,'$.T7') AS T7,JSON_VALUE(drow.PayloadJson,'$.T8') AS T8
) d
WHERE a.Debit<>0 OR a.Credit<>0;

INSERT dbo.FinanceTadbirJournalLineImports
(CompanyId,JournalLineId,SourceFiscalPeriodId,SourceArticleId,SourceDetailAccountId,SourceCostCenterCode,
 SourceProjectCode,SourceCurrencyId,SourceCurrencyValue,OriginalDebit,OriginalCredit,NormalizationNote,SourcePayloadSha256)
SELECT @CompanyId,l.JournalLineId,a.SourceFiscalPeriodId,a.SourceArticleId,a.SourceDetailAccountId,
       a.SourceCostCenterCode,a.SourceProjectCode,a.SourceCurrencyId,a.SourceCurrencyValue,a.SourceDebit,a.SourceCredit,
       CASE WHEN a.Debit=0 AND a.Credit=0 THEN N'مبلغ کمتر از نیم ریال پس از گردکردن به ریال؛ در دفتر کل ثبت نشده و در منشأ نگهداری شده است.'
            WHEN a.SourceDebit<0 OR a.SourceCredit<0 THEN N'علامت منفی منبع به سمت بدهکار/بستانکار معادل منتقل شده؛ مقادیر خام حفظ شده است.'
            WHEN ABS(a.SourceDebit-ROUND(a.SourceDebit,0))>0.01 OR ABS(a.SourceCredit-ROUND(a.SourceCredit,0))>0.01
                 THEN N'مبلغ float منبع به نزدیک‌ترین ریال گرد شده؛ مقدار خام در منشأ حفظ شده است.'
            ELSE NULL END,
       CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(varbinary(max),a.PayloadJson)),2)
FROM #SourceArticles a
JOIN #JournalIds j ON j.SourceTransactionId=a.SourceTransactionId
LEFT JOIN #LineIds l ON l.JournalId=j.JournalId AND l.LineNumber=a.SourceLineNumber;

INSERT dbo.FinanceTadbirJournalImports
(CompanyId,SourceFiscalPeriodId,SourceTransactionId,SourceSanadNo,SourceDate,SourceLineCount,ImportedLineCount,OmittedLineCount,
 SourceDebit,SourceCredit,Difference,Status,JournalId,ReviewReason,SourcePayloadSha256,ImportedByUserId,ImportedAtUtc)
SELECT @CompanyId,t.SourceFiscalPeriodId,t.SourceTransactionId,t.SourceSanadNo,t.JournalDate,t.SourceLineCount,
       COALESCE(s.ImportedLineCount,0),COALESCE(s.OmittedLineCount,0),
       COALESCE(raw.SourceDebit,0),COALESCE(raw.SourceCredit,0),COALESCE(raw.SourceDebit,0)-COALESCE(raw.SourceCredit,0),
       CASE WHEN t.SourceLineCount=0 THEN 3 ELSE 1 END,
       j.JournalId,
       CASE WHEN t.SourceLineCount=0 THEN N'سند در منبع ثبت نهایی شده اما هیچ ردیف آرتیکل ندارد؛ از دفتر کل کنار گذاشته شد.'
            WHEN COALESCE(s.OmittedLineCount,0)>0 THEN N'ردیف‌های کمتر از نیم ریال در دفتر کل صفر شدند؛ داده خام آنها در جدول منشأ حفظ شده است.'
            WHEN EXISTS(SELECT 1 FROM #SourceArticles a WHERE a.SourceTransactionId=t.SourceTransactionId AND (a.SourceDebit<0 OR a.SourceCredit<0))
                 THEN N'علامت منفی ردیف منبع به سمت حسابداری معادل منتقل شده؛ مقادیر خام و اثر تبدیل در جزئیات منشأ ثبت شده است.'
            WHEN ABS(COALESCE(raw.SourceDebit,0)-COALESCE(raw.SourceCredit,0))>0.01
                 THEN N'اختلاف اعشاری ناشی از float منبع وجود داشت؛ ثبت عملیاتی پس از گردکردن به ریال متوازن است.'
            ELSE NULL END,
       CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(varbinary(max),t.PayloadJson)),2),
       @Actor,SYSUTCDATETIME()
FROM #SourceTransactions t
LEFT JOIN #JournalSummary s ON s.SourceTransactionId=t.SourceTransactionId
LEFT JOIN #JournalIds j ON j.SourceTransactionId=t.SourceTransactionId
OUTER APPLY
(
 SELECT SUM(SourceDebit) SourceDebit,SUM(SourceCredit) SourceCredit
 FROM #SourceArticles a WHERE a.SourceTransactionId=t.SourceTransactionId
) raw;

INSERT dbo.FinanceAuditEvents(CompanyId,EntityType,EntityId,ActionKey,PreviousValue,NewValue,UserId,OccurredAtUtc)
SELECT @CompanyId,N'FinanceJournal',CONVERT(nvarchar(80),j.JournalId),N'ImportPosted',NULL,
       CONCAT(N'Tadbir FP=',j.SourceFiscalPeriodId,N'; TransactionId=',j.SourceTransactionId),
       @Actor,SYSUTCDATETIME()
FROM #JournalIds j;

IF (SELECT COUNT(*) FROM dbo.FinanceTadbirJournalImports WHERE CompanyId=@CompanyId)<>2515
    THROW 51114, 'Journal import control rows do not reconcile to the source count.', 1;
IF (SELECT COUNT(*) FROM dbo.FinanceJournals WHERE CompanyId=@CompanyId AND SourceModule=N'TadbirImport')<>2514
    THROW 51115, 'Operational journal count does not reconcile to the eligible source documents.', 1;
IF (SELECT COUNT(*) FROM dbo.FinanceJournalLines l JOIN dbo.FinanceJournals j ON j.CompanyId=l.CompanyId AND j.Id=l.JournalId
    WHERE j.CompanyId=@CompanyId AND j.SourceModule=N'TadbirImport')<>314622
    THROW 51116, 'Operational line count does not reconcile after the three documented sub-Rial omissions.', 1;

SELECT N'Historical account versions' AS ControlName,COUNT(*) AS ControlValue FROM dbo.FinanceTadbirAccountMappings WHERE CompanyId=@CompanyId
UNION ALL SELECT N'Operational journals',COUNT(*) FROM dbo.FinanceJournals WHERE CompanyId=@CompanyId AND SourceModule=N'TadbirImport'
UNION ALL SELECT N'Operational journal lines',COUNT(*) FROM dbo.FinanceJournalLines l JOIN dbo.FinanceJournals j ON j.CompanyId=l.CompanyId AND j.Id=l.JournalId WHERE j.CompanyId=@CompanyId AND j.SourceModule=N'TadbirImport'
UNION ALL SELECT N'Import control rows',COUNT(*) FROM dbo.FinanceTadbirJournalImports WHERE CompanyId=@CompanyId
UNION ALL SELECT N'Posted journals',COUNT(*) FROM dbo.FinanceJournals WHERE CompanyId=@CompanyId AND SourceModule=N'TadbirImport' AND Status=4
UNION ALL SELECT N'Skipped empty source journals',COUNT(*) FROM dbo.FinanceTadbirJournalImports WHERE CompanyId=@CompanyId AND Status=3
UNION ALL SELECT N'Lines with source provenance',COUNT(*) FROM dbo.FinanceTadbirJournalLineImports WHERE CompanyId=@CompanyId
UNION ALL SELECT N'Provenance-only sub-Rial lines',COUNT(*) FROM dbo.FinanceTadbirJournalLineImports WHERE CompanyId=@CompanyId AND JournalLineId IS NULL;

IF @Execute=1 COMMIT TRANSACTION;
ELSE ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
