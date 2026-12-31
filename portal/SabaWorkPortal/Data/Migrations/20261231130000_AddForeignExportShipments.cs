using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261231130000_AddForeignExportShipments")]
public sealed class AddForeignExportShipments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddUniqueConstraint(
            name: "AK_SalesOrderLines_CompanyId_SalesOrderId_Id",
            table: "SalesOrderLines",
            columns: new[] { "CompanyId", "SalesOrderId", "Id" });
        migrationBuilder.AddUniqueConstraint(
            name: "AK_ForeignExportOrders_CompanyId_SalesOrderId_Id",
            table: "ForeignExportOrders",
            columns: new[] { "CompanyId", "SalesOrderId", "Id" });
        migrationBuilder.AddUniqueConstraint(
            name: "AK_ForeignCustomsDeclarations_CompanyId_ForeignExportOrderId_Id",
            table: "ForeignCustomsDeclarations",
            columns: new[] { "CompanyId", "ForeignExportOrderId", "Id" });

        migrationBuilder.CreateTable(
            name: "ForeignExportShipments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                SalesOrderId = table.Column<int>(type: "int", nullable: false),
                ForeignExportOrderId = table.Column<int>(type: "int", nullable: false),
                ForeignCustomsDeclarationId = table.Column<int>(type: "int", nullable: false),
                ShipmentNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                TransportMode = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                CarrierName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                CarrierBookingReference = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                BillOfLadingNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ContainerNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                SealNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                VesselOrFlightNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                VoyageNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                DeparturePort = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                DestinationPort = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                PlannedDepartureAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ActualDepartureAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                EstimatedArrivalAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ActualArrivalAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                FreightAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                FreightCurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                InsuranceAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                InsuranceCurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignExportShipments", x => x.Id);
                table.UniqueConstraint("AK_ForeignExportShipments_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.CheckConstraint("CK_ForeignExportShipments_Status", "[Status] BETWEEN 0 AND 6");
                table.CheckConstraint("CK_ForeignExportShipments_TransportMode", "[TransportMode] BETWEEN 1 AND 5");
                table.CheckConstraint("CK_ForeignExportShipments_Costs", "[FreightAmount] >= 0 AND [InsuranceAmount] >= 0");
                table.CheckConstraint("CK_ForeignExportShipments_CurrencyCodes", "LEN([FreightCurrencyCode]) = 3 AND LEN([InsuranceCurrencyCode]) = 3");
                table.ForeignKey(
                    name: "FK_ForeignExportShipments_ForeignExportOrders_CompanyId_SalesOrderId_ForeignExportOrderId",
                    columns: x => new { x.CompanyId, x.SalesOrderId, x.ForeignExportOrderId },
                    principalTable: "ForeignExportOrders",
                    principalColumns: new[] { "CompanyId", "SalesOrderId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ForeignExportShipments_ForeignCustomsDeclarations_CompanyId_ForeignExportOrderId_ForeignCustomsDeclarationId",
                    columns: x => new { x.CompanyId, x.ForeignExportOrderId, x.ForeignCustomsDeclarationId },
                    principalTable: "ForeignCustomsDeclarations",
                    principalColumns: new[] { "CompanyId", "ForeignExportOrderId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ForeignExportShipmentLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                ShipmentId = table.Column<int>(type: "int", nullable: false),
                SalesOrderId = table.Column<int>(type: "int", nullable: false),
                SalesOrderLineId = table.Column<int>(type: "int", nullable: false),
                InventoryItemId = table.Column<int>(type: "int", nullable: true),
                InventoryLotId = table.Column<long>(type: "bigint", nullable: true),
                ProductCodeSnapshot = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ProductNameSnapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Unit = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                PackageCount = table.Column<int>(type: "int", nullable: false),
                NetWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                GrossWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignExportShipmentLines", x => x.Id);
                table.UniqueConstraint("AK_ForeignExportShipmentLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.CheckConstraint("CK_ForeignExportShipmentLines_Quantity", "[Quantity] > 0 AND [PackageCount] > 0");
                table.CheckConstraint("CK_ForeignExportShipmentLines_LotReference", "[InventoryLotId] IS NULL OR [InventoryItemId] IS NOT NULL");
                table.CheckConstraint("CK_ForeignExportShipmentLines_Weights", "[NetWeightKg] >= 0 AND [GrossWeightKg] >= [NetWeightKg]");
                table.ForeignKey(
                    name: "FK_ForeignExportShipmentLines_ForeignExportShipments_CompanyId_ShipmentId",
                    columns: x => new { x.CompanyId, x.ShipmentId },
                    principalTable: "ForeignExportShipments",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ForeignExportShipmentLines_SalesOrderLines_CompanyId_SalesOrderId_SalesOrderLineId",
                    columns: x => new { x.CompanyId, x.SalesOrderId, x.SalesOrderLineId },
                    principalTable: "SalesOrderLines",
                    principalColumns: new[] { "CompanyId", "SalesOrderId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ForeignExportShipmentLines_InventoryLots_CompanyId_InventoryItemId_InventoryLotId",
                    columns: x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId },
                    principalTable: "InventoryLots",
                    principalColumns: new[] { "CompanyId", "InventoryItemId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ForeignExportShipmentStatusEvents",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                ShipmentId = table.Column<int>(type: "int", nullable: false),
                FromStatus = table.Column<int>(type: "int", nullable: false),
                ToStatus = table.Column<int>(type: "int", nullable: false),
                Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignExportShipmentStatusEvents", x => x.Id);
                table.ForeignKey(
                    name: "FK_ForeignExportShipmentStatusEvents_ForeignExportShipments_CompanyId_ShipmentId",
                    columns: x => new { x.CompanyId, x.ShipmentId },
                    principalTable: "ForeignExportShipments",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_ForeignExportShipmentStatusEvents_FromStatus", "[FromStatus] BETWEEN 0 AND 6");
                table.CheckConstraint("CK_ForeignExportShipmentStatusEvents_ToStatus", "[ToStatus] BETWEEN 0 AND 6");
            });

        migrationBuilder.CreateIndex("IX_ForeignExportShipments_CompanyId_ShipmentNumber", "ForeignExportShipments", new[] { "CompanyId", "ShipmentNumber" }, unique: true);
        migrationBuilder.CreateIndex("IX_ForeignExportShipments_CompanyId_Status_PlannedDepartureAtUtc", "ForeignExportShipments", new[] { "CompanyId", "Status", "PlannedDepartureAtUtc" });
        migrationBuilder.CreateIndex("IX_ForeignExportShipments_CompanyId_ForeignCustomsDeclarationId", "ForeignExportShipments", new[] { "CompanyId", "ForeignCustomsDeclarationId" });
        migrationBuilder.CreateIndex("IX_ForeignExportShipmentLines_CompanyId_ShipmentId_SalesOrderLineId", "ForeignExportShipmentLines", new[] { "CompanyId", "ShipmentId", "SalesOrderLineId" }, unique: true);
        migrationBuilder.CreateIndex("IX_ForeignExportShipmentLines_CompanyId_SalesOrderId_SalesOrderLineId", "ForeignExportShipmentLines", new[] { "CompanyId", "SalesOrderId", "SalesOrderLineId" });
        migrationBuilder.CreateIndex("IX_ForeignExportShipmentLines_CompanyId_InventoryItemId_InventoryLotId", "ForeignExportShipmentLines", new[] { "CompanyId", "InventoryItemId", "InventoryLotId" });
        migrationBuilder.CreateIndex("IX_ForeignExportShipmentStatusEvents_CompanyId_ShipmentId_ChangedAtUtc", "ForeignExportShipmentStatusEvents", new[] { "CompanyId", "ShipmentId", "ChangedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ForeignExportShipmentStatusEvents");
        migrationBuilder.DropTable(name: "ForeignExportShipmentLines");
        migrationBuilder.DropTable(name: "ForeignExportShipments");
        migrationBuilder.DropUniqueConstraint("AK_ForeignCustomsDeclarations_CompanyId_ForeignExportOrderId_Id", "ForeignCustomsDeclarations");
        migrationBuilder.DropUniqueConstraint("AK_ForeignExportOrders_CompanyId_SalesOrderId_Id", "ForeignExportOrders");
        migrationBuilder.DropUniqueConstraint("AK_SalesOrderLines_CompanyId_SalesOrderId_Id", "SalesOrderLines");
    }
}
