using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261209120000_AddProductionBomAndOrders")]
public sealed class AddProductionBomAndOrders : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProductionBoms",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ProductItemId = table.Column<int>(type: "int", nullable: false),
                Revision = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductionBoms", x => x.Id);
                table.UniqueConstraint("AK_ProductionBoms_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey("FK_ProductionBoms_InventoryItems_CompanyId_ProductItemId",
                    x => new { x.CompanyId, x.ProductItemId }, "InventoryItems",
                    new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProductionBomLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                BomId = table.Column<int>(type: "int", nullable: false),
                MaterialItemId = table.Column<int>(type: "int", nullable: false),
                Sequence = table.Column<int>(type: "int", nullable: false),
                QuantityPerUnit = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                ScrapAllowancePercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                OperationName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductionBomLines", x => x.Id);
                table.ForeignKey("FK_ProductionBomLines_ProductionBoms_CompanyId_BomId",
                    x => new { x.CompanyId, x.BomId }, "ProductionBoms",
                    new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_ProductionBomLines_InventoryItems_CompanyId_MaterialItemId",
                    x => new { x.CompanyId, x.MaterialItemId }, "InventoryItems",
                    new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProductionOrders",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                OrderNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                BomId = table.Column<int>(type: "int", nullable: false),
                PlannedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                GoodQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                PlannedStartUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                PlannedEndUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductionOrders", x => x.Id);
                table.UniqueConstraint("AK_ProductionOrders_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey("FK_ProductionOrders_ProductionBoms_CompanyId_BomId",
                    x => new { x.CompanyId, x.BomId }, "ProductionBoms",
                    new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_ProductionBoms_CompanyId_ProductItemId_Code_Revision",
            "ProductionBoms", new[] { "CompanyId", "ProductItemId", "Code", "Revision" }, unique: true);
        migrationBuilder.CreateIndex("IX_ProductionBomLines_CompanyId_BomId_Sequence",
            "ProductionBomLines", new[] { "CompanyId", "BomId", "Sequence" }, unique: true);
        migrationBuilder.CreateIndex("IX_ProductionBomLines_CompanyId_MaterialItemId",
            "ProductionBomLines", new[] { "CompanyId", "MaterialItemId" });
        migrationBuilder.CreateIndex("IX_ProductionOrders_CompanyId_OrderNumber",
            "ProductionOrders", new[] { "CompanyId", "OrderNumber" }, unique: true);
        migrationBuilder.CreateIndex("IX_ProductionOrders_CompanyId_BomId_Status",
            "ProductionOrders", new[] { "CompanyId", "BomId", "Status" });
        migrationBuilder.AddCheckConstraint("CK_ProductionBomLines_QuantityPositive", "ProductionBomLines", "[QuantityPerUnit] > (0)");
        migrationBuilder.AddCheckConstraint("CK_ProductionBomLines_ScrapRange", "ProductionBomLines", "[ScrapAllowancePercent] >= (0) AND [ScrapAllowancePercent] <= (100)");
        migrationBuilder.AddCheckConstraint("CK_ProductionOrders_PlannedQuantityPositive", "ProductionOrders", "[PlannedQuantity] > (0)");
        migrationBuilder.AddCheckConstraint("CK_ProductionOrders_GoodQuantityNonNegative", "ProductionOrders", "[GoodQuantity] >= (0)");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ProductionBomLines");
        migrationBuilder.DropTable(name: "ProductionOrders");
        migrationBuilder.DropTable(name: "ProductionBoms");
    }
}
