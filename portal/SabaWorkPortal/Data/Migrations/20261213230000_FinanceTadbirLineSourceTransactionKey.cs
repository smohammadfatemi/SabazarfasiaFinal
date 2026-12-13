using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinanceTadbirLineSourceTransactionKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SourceTransactionId",
                table: "FinanceTadbirJournalLineImports",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE lineImport
SET SourceTransactionId =
    CASE
        WHEN parsed.SourceTransactionId > 0 THEN parsed.SourceTransactionId
        ELSE -CONVERT(int, lineImport.Id)
    END,
    NormalizationNote =
    CASE
        WHEN parsed.SourceTransactionId > 0 THEN lineImport.NormalizationNote
        WHEN NULLIF(lineImport.NormalizationNote, '') IS NULL THEN 'LEGACY_SOURCE_TRANSACTION_UNKNOWN'
        ELSE LEFT(lineImport.NormalizationNote + ';LEGACY_SOURCE_TRANSACTION_UNKNOWN', 200)
    END
FROM dbo.FinanceTadbirJournalLineImports AS lineImport
LEFT JOIN dbo.FinanceJournalLines AS journalLine
    ON journalLine.CompanyId = lineImport.CompanyId
   AND journalLine.Id = lineImport.JournalLineId
LEFT JOIN dbo.FinanceJournals AS journal
    ON journal.CompanyId = journalLine.CompanyId
   AND journal.Id = journalLine.JournalId
CROSS APPLY
(
    SELECT TRY_CONVERT(int,
        CASE
            WHEN CHARINDEX(':', COALESCE(journal.SourceDocumentId, '')) > 0
            THEN SUBSTRING(journal.SourceDocumentId, CHARINDEX(':', journal.SourceDocumentId) + 1, 80)
            ELSE NULL
        END) AS SourceTransactionId
) AS parsed
WHERE lineImport.SourceTransactionId IS NULL;
");

            migrationBuilder.AlterColumn<int>(
                name: "SourceTransactionId",
                table: "FinanceTadbirJournalLineImports",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "IX_FinanceTadbirJournalLineImports_CompanyId_SourceFiscalPeriodId_SourceArticleId",
                table: "FinanceTadbirJournalLineImports");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirJournalLineImports_CompanyId_SourceFiscalPeriodId_SourceTransactionId_SourceArticleId",
                table: "FinanceTadbirJournalLineImports",
                columns: new[] { "CompanyId", "SourceFiscalPeriodId", "SourceTransactionId", "SourceArticleId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS
(
    SELECT 1
    FROM dbo.FinanceTadbirJournalLineImports
    GROUP BY CompanyId, SourceFiscalPeriodId, SourceArticleId
    HAVING COUNT_BIG(*) > 1
)
    THROW 51200, 'Cannot roll back source transaction identity while duplicate source article IDs exist.', 1;
");

            migrationBuilder.DropIndex(
                name: "IX_FinanceTadbirJournalLineImports_CompanyId_SourceFiscalPeriodId_SourceTransactionId_SourceArticleId",
                table: "FinanceTadbirJournalLineImports");

            migrationBuilder.DropColumn(
                name: "SourceTransactionId",
                table: "FinanceTadbirJournalLineImports");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirJournalLineImports_CompanyId_SourceFiscalPeriodId_SourceArticleId",
                table: "FinanceTadbirJournalLineImports",
                columns: new[] { "CompanyId", "SourceFiscalPeriodId", "SourceArticleId" },
                unique: true);
        }
    }
}