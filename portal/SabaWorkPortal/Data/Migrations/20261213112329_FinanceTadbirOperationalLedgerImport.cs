using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinanceTadbirOperationalLedgerImport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FinanceTadbirAccountMappings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    FiscalPeriodId = table.Column<int>(type: "int", nullable: false),
                    SourceFiscalPeriodId = table.Column<int>(type: "int", nullable: false),
                    SourceAccountId = table.Column<int>(type: "int", nullable: false),
                    SourceAccountCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SourceAccountName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceParentAccountCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SourceLevel = table.Column<short>(type: "smallint", nullable: false),
                    SourceCategory = table.Column<short>(type: "smallint", nullable: false),
                    PortalAccountId = table.Column<int>(type: "int", nullable: false),
                    RequiresReview = table.Column<bool>(type: "bit", nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceTadbirAccountMappings", x => x.Id);
                    table.UniqueConstraint("AK_FinanceTadbirAccountMappings_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceTadbirAccountMappings_FinanceAccounts_CompanyId_PortalAccountId",
                        columns: x => new { x.CompanyId, x.PortalAccountId },
                        principalTable: "FinanceAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceTadbirAccountMappings_FinanceFiscalPeriods_CompanyId_FiscalPeriodId",
                        columns: x => new { x.CompanyId, x.FiscalPeriodId },
                        principalTable: "FinanceFiscalPeriods",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceTadbirJournalImports",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SourceFiscalPeriodId = table.Column<int>(type: "int", nullable: false),
                    SourceTransactionId = table.Column<int>(type: "int", nullable: false),
                    SourceSanadNo = table.Column<int>(type: "int", nullable: false),
                    SourceDate = table.Column<DateOnly>(type: "date", nullable: true),
                    SourceLineCount = table.Column<int>(type: "int", nullable: false),
                    ImportedLineCount = table.Column<int>(type: "int", nullable: false),
                    OmittedLineCount = table.Column<int>(type: "int", nullable: false),
                    SourceDebit = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    SourceCredit = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    Difference = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    JournalId = table.Column<int>(type: "int", nullable: true),
                    ReviewReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SourcePayloadSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ImportedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceTadbirJournalImports", x => x.Id);
                    table.UniqueConstraint("AK_FinanceTadbirJournalImports_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceTadbirJournalImports_FinanceJournals_CompanyId_JournalId",
                        columns: x => new { x.CompanyId, x.JournalId },
                        principalTable: "FinanceJournals",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceTadbirJournalLineImports",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    JournalLineId = table.Column<long>(type: "bigint", nullable: true),
                    SourceFiscalPeriodId = table.Column<int>(type: "int", nullable: false),
                    SourceArticleId = table.Column<int>(type: "int", nullable: false),
                    SourceDetailAccountId = table.Column<int>(type: "int", nullable: false),
                    SourceCostCenterCode = table.Column<int>(type: "int", nullable: false),
                    SourceProjectCode = table.Column<int>(type: "int", nullable: false),
                    SourceCurrencyId = table.Column<int>(type: "int", nullable: false),
                    SourceCurrencyValue = table.Column<decimal>(type: "decimal(28,6)", precision: 28, scale: 6, nullable: false),
                    OriginalDebit = table.Column<decimal>(type: "decimal(28,6)", precision: 28, scale: 6, nullable: false),
                    OriginalCredit = table.Column<decimal>(type: "decimal(28,6)", precision: 28, scale: 6, nullable: false),
                    NormalizationNote = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SourcePayloadSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceTadbirJournalLineImports", x => x.Id);
                    table.UniqueConstraint("AK_FinanceTadbirJournalLineImports_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceTadbirJournalLineImports_FinanceJournalLines_CompanyId_JournalLineId",
                        columns: x => new { x.CompanyId, x.JournalLineId },
                        principalTable: "FinanceJournalLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirAccountMappings_CompanyId_FiscalPeriodId",
                table: "FinanceTadbirAccountMappings",
                columns: new[] { "CompanyId", "FiscalPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirAccountMappings_CompanyId_PortalAccountId",
                table: "FinanceTadbirAccountMappings",
                columns: new[] { "CompanyId", "PortalAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirAccountMappings_CompanyId_SourceFiscalPeriodId_SourceAccountCode",
                table: "FinanceTadbirAccountMappings",
                columns: new[] { "CompanyId", "SourceFiscalPeriodId", "SourceAccountCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirJournalImports_CompanyId_JournalId",
                table: "FinanceTadbirJournalImports",
                columns: new[] { "CompanyId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirJournalImports_CompanyId_SourceFiscalPeriodId_SourceTransactionId",
                table: "FinanceTadbirJournalImports",
                columns: new[] { "CompanyId", "SourceFiscalPeriodId", "SourceTransactionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirJournalLineImports_CompanyId_JournalLineId",
                table: "FinanceTadbirJournalLineImports",
                columns: new[] { "CompanyId", "JournalLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirJournalLineImports_CompanyId_SourceFiscalPeriodId_SourceArticleId",
                table: "FinanceTadbirJournalLineImports",
                columns: new[] { "CompanyId", "SourceFiscalPeriodId", "SourceArticleId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinanceTadbirAccountMappings");

            migrationBuilder.DropTable(
                name: "FinanceTadbirJournalImports");

            migrationBuilder.DropTable(
                name: "FinanceTadbirJournalLineImports");
        }
    }
}
