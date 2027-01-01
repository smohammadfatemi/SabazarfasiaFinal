using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddForeignExportShipmentContainers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ForeignExportShipmentContainers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ShipmentId = table.Column<int>(type: "int", nullable: false),
                    ContainerNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SealNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ContainerType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SizeCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TareWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    VerifiedGrossMassKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    PackageCount = table.Column<int>(type: "int", nullable: false),
                    NetWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    GrossWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    StuffedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SealedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GateInAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LoadedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForeignExportShipmentContainers", x => x.Id);
                    table.UniqueConstraint("AK_ForeignExportShipmentContainers_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ForeignExportShipmentContainers_Packages", "[PackageCount] >= 0");
                    table.CheckConstraint("CK_ForeignExportShipmentContainers_Status", "[Status] BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_ForeignExportShipmentContainers_Weights", "[TareWeightKg] >= 0 AND [VerifiedGrossMassKg] >= 0 AND [NetWeightKg] >= 0 AND [GrossWeightKg] >= [NetWeightKg]");
                    table.ForeignKey(
                        name: "FK_ForeignExportShipmentContainers_ForeignExportShipments_CompanyId_ShipmentId",
                        columns: x => new { x.CompanyId, x.ShipmentId },
                        principalTable: "ForeignExportShipments",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignExportShipmentContainers_CompanyId_ContainerNumber",
                table: "ForeignExportShipmentContainers",
                columns: new[] { "CompanyId", "ContainerNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ForeignExportShipmentContainers_CompanyId_ShipmentId_Status",
                table: "ForeignExportShipmentContainers",
                columns: new[] { "CompanyId", "ShipmentId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ForeignExportShipmentContainers");
        }
    }
}
