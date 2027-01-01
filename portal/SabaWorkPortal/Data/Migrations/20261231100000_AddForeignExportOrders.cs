using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261231100000_AddForeignExportOrders")]
public sealed class AddForeignExportOrders : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ForeignExportOrders",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                SalesOrderId = table.Column<int>(type: "int", nullable: false),
                ExportContractNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                BuyerReference = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                DestinationCountry = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                DestinationPort = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                IncotermsCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                PaymentInstrument = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                CustomsBroker = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                ExportLicenseNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                PlannedShipmentDateUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ActualShipmentDateUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                Status = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignExportOrders", x => x.Id);
                table.UniqueConstraint("AK_ForeignExportOrders_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.CheckConstraint("CK_ForeignExportOrders_Status", "[Status] BETWEEN 0 AND 6");
                table.ForeignKey(
                    name: "FK_ForeignExportOrders_SalesOrders_CompanyId_SalesOrderId",
                    columns: x => new { x.CompanyId, x.SalesOrderId },
                    principalTable: "SalesOrders",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportOrders_CompanyId_ExportContractNumber",
            table: "ForeignExportOrders",
            columns: new[] { "CompanyId", "ExportContractNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportOrders_CompanyId_SalesOrderId",
            table: "ForeignExportOrders",
            columns: new[] { "CompanyId", "SalesOrderId" });

        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportOrders_CompanyId_Status_PlannedShipmentDateUtc",
            table: "ForeignExportOrders",
            columns: new[] { "CompanyId", "Status", "PlannedShipmentDateUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "ForeignExportOrders");
}
