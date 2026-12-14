/*
  Operational data repair — Saba Zarf Asia / Tadbir chart of accounts
  Purpose:
    Tadbir has posted historical expense lines to source account 611003.
    The Portal account was imported as a non-posting parent account, so
    FinanceStatementCalculator omitted those valid expense movements and
    the balance sheet equation differed by the cumulative unposted balance.
  Safety:
    - Take and verify a full database backup before running.
    - CompanyId is intentionally scoped to 1.
    - Requires the Tadbir source mapping to point to this exact account.
    - Does not alter journal amounts or source provenance.
    - Idempotent: already-correct state is a no-op.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @CompanyId int = 1;
DECLARE @AccountCode nvarchar(64) = N'611003';
DECLARE @ActionKey nvarchar(40) = N'FinanceAccountPostingFix';
DECLARE @Actor nvarchar(450) = N'system:finance-audit-reconciliation';
DECLARE @Now datetime2 = SYSUTCDATETIME();
DECLARE @AccountId int;

BEGIN TRY
    BEGIN TRANSACTION;

    SELECT @AccountId = Id
    FROM dbo.FinanceAccounts WITH (UPDLOCK, HOLDLOCK)
    WHERE CompanyId = @CompanyId AND Code = @AccountCode;

    IF @AccountId IS NULL
        THROW 51300, N'حساب 611003 در شرکت هدف پیدا نشد.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.FinanceTadbirAccountMappings
        WHERE CompanyId = @CompanyId
          AND SourceAccountCode = @AccountCode
          AND PortalAccountId = @AccountId
    )
        THROW 51301, N'نگاشت حساب منشأ تدبیر با حساب پورتال مطابقت ندارد.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.FinanceAccounts
        WHERE CompanyId = @CompanyId AND Id = @AccountId AND IsPosting = 0
    )
    BEGIN
        UPDATE dbo.FinanceAccounts
        SET IsPosting = 1
        WHERE CompanyId = @CompanyId AND Id = @AccountId AND IsPosting = 0;

        IF @@ROWCOUNT <> 1
            THROW 51302, N'تغییر وضعیت ثبت حساب انجام نشد.', 1;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.FinanceAuditEvents
            WHERE CompanyId = @CompanyId
              AND EntityType = N'FinanceAccount'
              AND EntityId = CONVERT(nvarchar(80), @AccountId)
              AND ActionKey = @ActionKey
        )
        BEGIN
            INSERT dbo.FinanceAuditEvents
                (CompanyId, EntityType, EntityId, ActionKey, PreviousValue, NewValue, UserId, OccurredAtUtc)
            VALUES
                (@CompanyId, N'FinanceAccount', CONVERT(nvarchar(80), @AccountId), @ActionKey,
                 N'Code=611003;IsPosting=0',
                 N'Code=611003;IsPosting=1;Source Tadbir posted to this account',
                 @Actor, @Now);
        END
    END

    COMMIT TRANSACTION;

    SELECT Id, Code, Name, AccountType, Nature, ParentAccountId, IsPosting
    FROM dbo.FinanceAccounts
    WHERE CompanyId = @CompanyId AND Id = @AccountId;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
