using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinanceDetailLedgerFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DetailAccountId",
                table: "FinanceJournalLines",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FinanceDetailAccounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    ParentDetailAccountId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RequiresReview = table.Column<bool>(type: "bit", nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceDetailAccounts", x => x.Id);
                    table.UniqueConstraint("AK_FinanceDetailAccounts_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_FinanceDetailAccounts_Level", "[Level] BETWEEN 1 AND 8");
                    table.ForeignKey(
                        name: "FK_FinanceDetailAccounts_FinanceDetailAccounts_CompanyId_ParentDetailAccountId",
                        columns: x => new { x.CompanyId, x.ParentDetailAccountId },
                        principalTable: "FinanceDetailAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceAccountDetailMappings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    FiscalPeriodId = table.Column<int>(type: "int", nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    DetailAccountId = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    SourceDetailAccountId = table.Column<int>(type: "int", nullable: true),
                    SourceFiscalPeriodId = table.Column<int>(type: "int", nullable: true),
                    RequiresReview = table.Column<bool>(type: "bit", nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceAccountDetailMappings", x => x.Id);
                    table.UniqueConstraint("AK_FinanceAccountDetailMappings_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceAccountDetailMappings_FinanceAccounts_CompanyId_AccountId",
                        columns: x => new { x.CompanyId, x.AccountId },
                        principalTable: "FinanceAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceAccountDetailMappings_FinanceDetailAccounts_CompanyId_DetailAccountId",
                        columns: x => new { x.CompanyId, x.DetailAccountId },
                        principalTable: "FinanceDetailAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceAccountDetailMappings_FinanceFiscalPeriods_CompanyId_FiscalPeriodId",
                        columns: x => new { x.CompanyId, x.FiscalPeriodId },
                        principalTable: "FinanceFiscalPeriods",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceJournalLines_CompanyId_DetailAccountId",
                table: "FinanceJournalLines",
                columns: new[] { "CompanyId", "DetailAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAccountDetailMappings_CompanyId_AccountId",
                table: "FinanceAccountDetailMappings",
                columns: new[] { "CompanyId", "AccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAccountDetailMappings_CompanyId_DetailAccountId",
                table: "FinanceAccountDetailMappings",
                columns: new[] { "CompanyId", "DetailAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAccountDetailMappings_CompanyId_FiscalPeriodId_AccountId_DetailAccountId",
                table: "FinanceAccountDetailMappings",
                columns: new[] { "CompanyId", "FiscalPeriodId", "AccountId", "DetailAccountId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceDetailAccounts_CompanyId_Code",
                table: "FinanceDetailAccounts",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceDetailAccounts_CompanyId_ParentDetailAccountId",
                table: "FinanceDetailAccounts",
                columns: new[] { "CompanyId", "ParentDetailAccountId" });

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceJournalLines_FinanceDetailAccounts_CompanyId_DetailAccountId",
                table: "FinanceJournalLines",
                columns: new[] { "CompanyId", "DetailAccountId" },
                principalTable: "FinanceDetailAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinanceJournalLines_FinanceDetailAccounts_CompanyId_DetailAccountId",
                table: "FinanceJournalLines");

            migrationBuilder.DropTable(
                name: "FinanceAccountDetailMappings");

            migrationBuilder.DropTable(
                name: "FinanceDetailAccounts");

            migrationBuilder.DropIndex(
                name: "IX_FinanceJournalLines_CompanyId_DetailAccountId",
                table: "FinanceJournalLines");

            migrationBuilder.DropColumn(
                name: "DetailAccountId",
                table: "FinanceJournalLines");
        }
    }
}
