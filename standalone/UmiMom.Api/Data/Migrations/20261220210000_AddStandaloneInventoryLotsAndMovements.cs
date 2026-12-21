using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations;

[DbContext(typeof(UmiMomDbContext))]
[Migration("20261220210000_AddStandaloneInventoryLotsAndMovements")]
public sealed class AddStandaloneInventoryLotsAndMovements : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "InventoryLots",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                LotCode = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                WarehouseCode = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                OnHandQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                ReservedQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                UnitCost = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                ReceivedOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                ExpiresOn = table.Column<DateOnly>(type: "TEXT", nullable: true),
                QualityStatus = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InventoryLots", x => x.Id);
                table.CheckConstraint("CK_UmiMomInventoryLot_OnHand", "CAST([OnHandQuantity] AS NUMERIC) >= 0");
                table.CheckConstraint("CK_UmiMomInventoryLot_Reserved", "CAST([ReservedQuantity] AS NUMERIC) >= 0 AND CAST([ReservedQuantity] AS NUMERIC) <= CAST([OnHandQuantity] AS NUMERIC)");
                table.CheckConstraint("CK_UmiMomInventoryLot_UnitCost", "CAST([UnitCost] AS NUMERIC) >= 0");
                table.ForeignKey("FK_InventoryLots_EngineeringItems_ItemId", x => x.ItemId, "EngineeringItems", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_InventoryLots_Projects_ProjectId", x => x.ProjectId, "Projects", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "InventoryMovements",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                LotId = table.Column<Guid>(type: "TEXT", nullable: false),
                MovementType = table.Column<int>(type: "INTEGER", nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                OccurredAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ReferenceCode = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InventoryMovements", x => x.Id);
                table.CheckConstraint("CK_UmiMomInventoryMovement_Quantity", "[Quantity] IS NULL OR CAST([Quantity] AS NUMERIC) > 0");
                table.ForeignKey("FK_InventoryMovements_InventoryLots_LotId", x => x.LotId, "InventoryLots", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_InventoryMovements_Projects_ProjectId", x => x.ProjectId, "Projects", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_InventoryLots_ItemId", "InventoryLots", "ItemId");
        migrationBuilder.CreateIndex("IX_InventoryLots_ProjectId_LotCode", "InventoryLots", new[] { "ProjectId", "LotCode" }, unique: true);
        migrationBuilder.CreateIndex("IX_InventoryLots_ProjectId_ItemId_QualityStatus_ExpiresOn_ReceivedOn",
            "InventoryLots", new[] { "ProjectId", "ItemId", "QualityStatus", "ExpiresOn", "ReceivedOn" });
        migrationBuilder.CreateIndex("IX_InventoryMovements_LotId", "InventoryMovements", "LotId");
        migrationBuilder.CreateIndex("IX_InventoryMovements_ProjectId_LotId_OccurredAtUtc",
            "InventoryMovements", new[] { "ProjectId", "LotId", "OccurredAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "InventoryMovements");
        migrationBuilder.DropTable(name: "InventoryLots");
    }
}
