using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261231110000_AddForeignCustomsDeclarations")]
public sealed class AddForeignCustomsDeclarations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ForeignCustomsDeclarations",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                ForeignExportOrderId = table.Column<int>(type: "int", nullable: false),
                DeclarationNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                CustomsSerialNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                HsCode = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                GoodsDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                CustomsOffice = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                CountryOfOrigin = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                DeclaredValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                DeclaredValueCurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                NetWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                GrossWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                PackageCount = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ClearedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                PermitReferences = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignCustomsDeclarations", x => x.Id);
                table.UniqueConstraint("AK_ForeignCustomsDeclarations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.CheckConstraint("CK_ForeignCustomsDeclarations_DeclaredValue", "[DeclaredValue] >= 0");
                table.CheckConstraint("CK_ForeignCustomsDeclarations_Weights", "[NetWeightKg] >= 0 AND [GrossWeightKg] >= [NetWeightKg]");
                table.CheckConstraint("CK_ForeignCustomsDeclarations_PackageCount", "[PackageCount] > 0");
                table.CheckConstraint("CK_ForeignCustomsDeclarations_Status", "[Status] BETWEEN 0 AND 5");
                table.ForeignKey(
                    name: "FK_ForeignCustomsDeclarations_ForeignExportOrders_CompanyId_ForeignExportOrderId",
                    columns: x => new { x.CompanyId, x.ForeignExportOrderId },
                    principalTable: "ForeignExportOrders",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ForeignCustomsDeclarations_CompanyId_DeclarationNumber",
            table: "ForeignCustomsDeclarations",
            columns: new[] { "CompanyId", "DeclarationNumber" },
            unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_ForeignCustomsDeclarations_CompanyId_CustomsSerialNumber",
            table: "ForeignCustomsDeclarations",
            columns: new[] { "CompanyId", "CustomsSerialNumber" },
            unique: true,
            filter: "[CustomsSerialNumber] IS NOT NULL");
        migrationBuilder.CreateIndex(
            name: "IX_ForeignCustomsDeclarations_CompanyId_ForeignExportOrderId_Status",
            table: "ForeignCustomsDeclarations",
            columns: new[] { "CompanyId", "ForeignExportOrderId", "Status" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "ForeignCustomsDeclarations");
}
