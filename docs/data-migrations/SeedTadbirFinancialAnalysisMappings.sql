/*
  One-time initial analytical mapping for the Tadbir chart of accounts.
  Run with SQLCMD:
    sqlcmd -S .\SQLEXPRESS -d SabaWorkPortal -E -C -b -v CompanyId=1 EffectiveFrom=2020-03-20 -i SeedTadbirFinancialAnalysisMappings.sql

  This script inserts mappings only. It never updates journals, journal lines or account masters.
  CreditSales and CreditPurchases are intentionally not auto-mapped because the source chart
  does not reliably distinguish cash transactions from credit transactions.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @CompanyId int = TRY_CONVERT(int, '$(CompanyId)');
DECLARE @EffectiveFrom date = TRY_CONVERT(date, '$(EffectiveFrom)', 23);
DECLARE @UserId nvarchar(450) = N'system:finance-chart-mapping-v1';

IF @CompanyId IS NULL OR @CompanyId <= 0
    THROW 51000, 'CompanyId must be supplied as a positive SQLCMD variable.', 1;
IF @EffectiveFrom IS NULL
    THROW 51001, 'EffectiveFrom must be supplied as YYYY-MM-DD.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Companies WHERE Id = @CompanyId)
    THROW 51002, 'The requested company does not exist.', 1;
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.FinanceAccountAnalysisMappings')
      AND name = N'IX_FinanceAccountAnalysisMappings_CompanyId_AccountId_Role_EffectiveFrom'
      AND is_unique = 1
)
    THROW 51003, 'The multi-role finance mapping migration must be applied first.', 1;

DECLARE @Seeded TABLE
(
    AccountId int NOT NULL,
    Role int NOT NULL,
    PRIMARY KEY (AccountId, Role)
);

BEGIN TRY
    BEGIN TRANSACTION;

    ;WITH Candidates AS
    (
        SELECT a.CompanyId, a.Id AS AccountId, a.Code, a.Name, v.Role, v.RuleLabel
        FROM dbo.FinanceAccounts a
        CROSS APPLY (VALUES
            (1, CASE WHEN a.Code LIKE '100%' OR a.Code LIKE '112%' OR a.Code LIKE '114%'
                          OR a.Code LIKE '115%' OR a.Code LIKE '116%' OR a.Code LIKE '117%'
                          OR a.Code LIKE '118%' OR a.Code LIKE '119%' OR a.Code LIKE '120%'
                     THEN N'گروه دارایی‌های جاری' END),
            (2, CASE WHEN a.Code LIKE '117%' THEN N'موجودی مواد و کالا' END),
            (3, CASE WHEN a.Code LIKE '100%' OR a.Code LIKE '112%'
                     THEN N'وجوه نقد و موجودی نزد بانک‌ها' END),
            (4, CASE WHEN a.Code LIKE '211%' OR a.Code LIKE '212%' OR a.Code LIKE '213%'
                          OR a.Code LIKE '214%' OR a.Code LIKE '215%' OR a.Code LIKE '290%'
                     THEN N'بدهی‌های جاری' END),
            (8, CASE WHEN a.Code LIKE '411%' OR a.Code LIKE '412%'
                     THEN N'فروش و برگشت از فروش' END),
            (9, CASE WHEN a.AccountType = 6
                     THEN N'بهای تمام‌شده کالای فروش‌رفته' END),
            (13, CASE WHEN a.Code LIKE '613%' THEN N'هزینه‌های مالی' END),
            (14, CASE WHEN a.Code LIKE '114%' OR a.Code LIKE '115%'
                      THEN N'اسناد و حساب‌های دریافتنی تجاری' END),
            (15, CASE WHEN a.Code LIKE '150%' OR a.Code LIKE '151%' OR a.Code LIKE '152%'
                      THEN N'دارایی‌های ثابت' END),
            (16, CASE WHEN a.Code LIKE '211%' OR a.Code LIKE '212%' OR a.Code LIKE '213%'
                      THEN N'اسناد و حساب‌های پرداختنی' END),
            (22, CASE WHEN a.Code LIKE '610%' OR a.Code LIKE '611%' OR a.Code LIKE '612%'
                          OR a.Code LIKE '653%'
                      THEN N'هزینه‌های تولیدی، فروش، اداری و دفتر تهران' END)
        ) v(Role, RuleLabel)
        WHERE a.CompanyId = @CompanyId
          AND a.IsPosting = 1
          AND (a.IsActive = 1 OR EXISTS
          (
              SELECT 1
              FROM dbo.FinanceJournalLines l
              JOIN dbo.FinanceJournals j
                ON j.CompanyId = l.CompanyId AND j.Id = l.JournalId
              WHERE l.CompanyId = a.CompanyId
                AND l.AccountId = a.Id
                AND j.Status = 4
          ))
          AND v.RuleLabel IS NOT NULL
    )
    INSERT dbo.FinanceAccountAnalysisMappings
        (CompanyId, AccountId, Role, EffectiveFrom, EffectiveTo, Note, CreatedByUserId, CreatedAtUtc)
    OUTPUT inserted.AccountId, inserted.Role INTO @Seeded(AccountId, Role)
    SELECT c.CompanyId, c.AccountId, c.Role, @EffectiveFrom, NULL,
           CONCAT(N'نگاشت اولیه مبتنی بر سرفصل تدبیر: ', c.RuleLabel,
                  N'؛ قابل بازبینی در صفحه نسبت‌های مالی.'),
           @UserId, SYSUTCDATETIME()
    FROM Candidates c
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.FinanceAccountAnalysisMappings m
        WHERE m.CompanyId = c.CompanyId
          AND m.AccountId = c.AccountId
          AND m.Role = c.Role
          AND m.EffectiveFrom = @EffectiveFrom
    );

    INSERT dbo.FinanceAuditEvents
        (CompanyId, EntityType, EntityId, ActionKey, PreviousValue, NewValue, UserId, OccurredAtUtc)
    SELECT @CompanyId, N'FinanceAccountAnalysisMapping',
           CONCAT(s.AccountId, N':', s.Role, N':', CONVERT(char(8), @EffectiveFrom, 112)),
           N'Seed', NULL,
           CONCAT(N'Role=', s.Role, N'; Account=', a.Code, N'; ', m.Note),
           @UserId, SYSUTCDATETIME()
    FROM @Seeded s
    JOIN dbo.FinanceAccountAnalysisMappings m
      ON m.CompanyId = @CompanyId AND m.AccountId = s.AccountId
     AND m.Role = s.Role AND m.EffectiveFrom = @EffectiveFrom
    JOIN dbo.FinanceAccounts a
      ON a.CompanyId = m.CompanyId AND a.Id = m.AccountId;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT Role, COUNT(*) AS TotalMappings
FROM dbo.FinanceAccountAnalysisMappings
WHERE CompanyId = @CompanyId
GROUP BY Role
ORDER BY Role;

SELECT COUNT(*) AS TotalMappingsForCompany
FROM dbo.FinanceAccountAnalysisMappings
WHERE CompanyId = @CompanyId;

SELECT COUNT(*) AS NewlyInsertedMappings FROM @Seeded;
