using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceTadbirSnapshotArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FinanceTadbirImportBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceDatabase = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceServer = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceSnapshotAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ImportedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ImportedRowCount = table.Column<int>(type: "int", nullable: false),
                    ImportedTableCount = table.Column<int>(type: "int", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ControlSummaryJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IsReadOnlyArchive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceTadbirImportBatches", x => x.Id);
                    table.UniqueConstraint("AK_FinanceTadbirImportBatches_CompanyId_Id", x => new { x.CompanyId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "FinanceTadbirImportRows",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    SourceTable = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ParentSourceKey = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    SourceFiscalPeriodId = table.Column<int>(type: "int", nullable: true),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceTadbirImportRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FinanceTadbirImportRows_FinanceTadbirImportBatches_CompanyId_BatchId",
                        columns: x => new { x.CompanyId, x.BatchId },
                        principalTable: "FinanceTadbirImportBatches",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirImportBatches_CompanyId_SourceSystem_SourceDatabase_ImportedAtUtc",
                table: "FinanceTadbirImportBatches",
                columns: new[] { "CompanyId", "SourceSystem", "SourceDatabase", "ImportedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirImportRows_CompanyId_BatchId_SourceTable_SourceFiscalPeriodId",
                table: "FinanceTadbirImportRows",
                columns: new[] { "CompanyId", "BatchId", "SourceTable", "SourceFiscalPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirImportRows_CompanyId_BatchId_SourceTable_SourceKey",
                table: "FinanceTadbirImportRows",
                columns: new[] { "CompanyId", "BatchId", "SourceTable", "SourceKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinanceTadbirImportRows");

            migrationBuilder.DropTable(
                name: "FinanceTadbirImportBatches");
        }
    }
}
