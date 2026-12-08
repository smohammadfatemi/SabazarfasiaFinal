using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261208180000_AddUserEquipmentRegister")]
public sealed class AddUserEquipmentRegister : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UserEquipment",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                AssetTag = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Manufacturer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SerialNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Location = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Condition = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                AssignedUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                AssignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ReturnedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                PurchasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                PurchasePrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_UserEquipment", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_UserEquipment_CompanyId_AssetTag",
            table: "UserEquipment", columns: new[] { "CompanyId", "AssetTag" }, unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_UserEquipment_CompanyId_AssignedUserId_Status",
            table: "UserEquipment", columns: new[] { "CompanyId", "AssignedUserId", "Status" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "UserEquipment");
    }
}
