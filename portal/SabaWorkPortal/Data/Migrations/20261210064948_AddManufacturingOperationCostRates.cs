using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddManufacturingOperationCostRates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DowntimeMinutes",
                table: "ProductionOperationEntries",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "CostRateId",
                table: "ProductionCostEntries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantitySnapshot",
                table: "ProductionCostEntries",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SourceOperationEntryId",
                table: "ProductionCostEntries",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitRateSnapshot",
                table: "ProductionCostEntries",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_ProductionOperationEntries_CompanyId_Id",
                table: "ProductionOperationEntries",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.CreateTable(
                name: "ManufacturingCostRates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RateType = table.Column<int>(type: "int", nullable: false),
                    UnitRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturingCostRates", x => x.Id);
                    table.UniqueConstraint("AK_ManufacturingCostRates_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ManufacturingCostRates_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostEntries_CompanyId_CostRateId",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "CostRateId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostEntries_CompanyId_SourceOperationEntryId_CostRateId",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "SourceOperationEntryId", "CostRateId" },
                unique: true,
                filter: "[SourceOperationEntryId] IS NOT NULL AND [CostRateId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturingCostRates_CompanyId_RateType_EffectiveFromUtc",
                table: "ManufacturingCostRates",
                columns: new[] { "CompanyId", "RateType", "EffectiveFromUtc" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionCostEntries_ManufacturingCostRates_CompanyId_CostRateId",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "CostRateId" },
                principalTable: "ManufacturingCostRates",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionCostEntries_ProductionOperationEntries_CompanyId_SourceOperationEntryId",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "SourceOperationEntryId" },
                principalTable: "ProductionOperationEntries",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductionCostEntries_ManufacturingCostRates_CompanyId_CostRateId",
                table: "ProductionCostEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionCostEntries_ProductionOperationEntries_CompanyId_SourceOperationEntryId",
                table: "ProductionCostEntries");

            migrationBuilder.DropTable(
                name: "ManufacturingCostRates");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ProductionOperationEntries_CompanyId_Id",
                table: "ProductionOperationEntries");

            migrationBuilder.DropIndex(
                name: "IX_ProductionCostEntries_CompanyId_CostRateId",
                table: "ProductionCostEntries");

            migrationBuilder.DropIndex(
                name: "IX_ProductionCostEntries_CompanyId_SourceOperationEntryId_CostRateId",
                table: "ProductionCostEntries");

            migrationBuilder.DropColumn(
                name: "DowntimeMinutes",
                table: "ProductionOperationEntries");

            migrationBuilder.DropColumn(
                name: "CostRateId",
                table: "ProductionCostEntries");

            migrationBuilder.DropColumn(
                name: "QuantitySnapshot",
                table: "ProductionCostEntries");

            migrationBuilder.DropColumn(
                name: "SourceOperationEntryId",
                table: "ProductionCostEntries");

            migrationBuilder.DropColumn(
                name: "UnitRateSnapshot",
                table: "ProductionCostEntries");
        }
    }
}
