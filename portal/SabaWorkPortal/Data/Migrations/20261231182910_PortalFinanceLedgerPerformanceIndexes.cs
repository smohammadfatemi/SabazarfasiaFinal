using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    public partial class PortalFinanceLedgerPerformanceIndexes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_FinanceJournalLines_CompanyId_JournalId_AccountId'
      AND object_id = OBJECT_ID(N'dbo.FinanceJournalLines'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_FinanceJournalLines_CompanyId_JournalId_AccountId]
    ON [dbo].[FinanceJournalLines] ([CompanyId], [JournalId], [AccountId])
    INCLUDE ([Debit], [Credit], [DetailAccountId]);
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_FinanceJournalLines_CompanyId_AccountId_JournalId'
      AND object_id = OBJECT_ID(N'dbo.FinanceJournalLines'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_FinanceJournalLines_CompanyId_AccountId_JournalId]
    ON [dbo].[FinanceJournalLines] ([CompanyId], [AccountId], [JournalId])
    INCLUDE ([Debit], [Credit], [DetailAccountId]);
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_FinanceJournals_CompanyId_Status_JournalDate_Id'
      AND object_id = OBJECT_ID(N'dbo.FinanceJournals'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_FinanceJournals_CompanyId_Status_JournalDate_Id]
    ON [dbo].[FinanceJournals] ([CompanyId], [Status], [JournalDate], [Id])
    INCLUDE ([FiscalPeriodId]);
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_FinanceAccounts_CompanyId_IsPosting_Id'
      AND object_id = OBJECT_ID(N'dbo.FinanceAccounts'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_FinanceAccounts_CompanyId_IsPosting_Id]
    ON [dbo].[FinanceAccounts] ([CompanyId], [IsPosting], [Id])
    INCLUDE ([Code], [AccountType], [IsActive], [Name], [Nature]);
END;
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FinanceAccounts_CompanyId_IsPosting_Id' AND object_id = OBJECT_ID(N'dbo.FinanceAccounts'))
    DROP INDEX [IX_FinanceAccounts_CompanyId_IsPosting_Id] ON [dbo].[FinanceAccounts];

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FinanceJournals_CompanyId_Status_JournalDate_Id' AND object_id = OBJECT_ID(N'dbo.FinanceJournals'))
    DROP INDEX [IX_FinanceJournals_CompanyId_Status_JournalDate_Id] ON [dbo].[FinanceJournals];

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FinanceJournalLines_CompanyId_AccountId_JournalId' AND object_id = OBJECT_ID(N'dbo.FinanceJournalLines'))
    DROP INDEX [IX_FinanceJournalLines_CompanyId_AccountId_JournalId] ON [dbo].[FinanceJournalLines];

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FinanceJournalLines_CompanyId_JournalId_AccountId' AND object_id = OBJECT_ID(N'dbo.FinanceJournalLines'))
    DROP INDEX [IX_FinanceJournalLines_CompanyId_JournalId_AccountId] ON [dbo].[FinanceJournalLines];
");
        }
    }
}
