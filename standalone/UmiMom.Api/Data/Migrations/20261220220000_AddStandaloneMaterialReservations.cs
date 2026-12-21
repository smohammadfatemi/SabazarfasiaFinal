using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations;

[DbContext(typeof(UmiMomDbContext))]
[Migration("20261220220000_AddStandaloneMaterialReservations")]
public sealed class AddStandaloneMaterialReservations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MaterialReservations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ReservationBatchId = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                ProductItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                ItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                LotId = table.Column<Guid>(type: "TEXT", nullable: false),
                ReferenceCode = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ReleasedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MaterialReservations", x => x.Id);
                table.CheckConstraint("CK_UmiMomMaterialReservation_Quantity", "CAST([Quantity] AS NUMERIC) > 0");
                table.ForeignKey("FK_MaterialReservations_EngineeringItems_ItemId", x => x.ItemId, "EngineeringItems", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_MaterialReservations_EngineeringItems_ProductItemId", x => x.ProductItemId, "EngineeringItems", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_MaterialReservations_InventoryLots_LotId", x => x.LotId, "InventoryLots", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_MaterialReservations_Projects_ProjectId", x => x.ProjectId, "Projects", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex("IX_MaterialReservations_ItemId", "MaterialReservations", "ItemId");
        migrationBuilder.CreateIndex("IX_MaterialReservations_LotId", "MaterialReservations", "LotId");
        migrationBuilder.CreateIndex("IX_MaterialReservations_ProductItemId", "MaterialReservations", "ProductItemId");
        migrationBuilder.CreateIndex("IX_MaterialReservations_ProjectId_ItemId_IsActive",
            "MaterialReservations", new[] { "ProjectId", "ItemId", "IsActive" });
        migrationBuilder.CreateIndex("IX_MaterialReservations_ProjectId_ReservationBatchId_IsActive",
            "MaterialReservations", new[] { "ProjectId", "ReservationBatchId", "IsActive" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "MaterialReservations");
    }
}
