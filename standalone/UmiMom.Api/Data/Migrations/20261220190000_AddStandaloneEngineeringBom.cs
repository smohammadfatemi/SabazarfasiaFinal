using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations;

[DbContext(typeof(UmiMomDbContext))]
[Migration("20261220190000_AddStandaloneEngineeringBom")]
public sealed class AddStandaloneEngineeringBom : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EngineeringItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                Code = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                ItemType = table.Column<int>(type: "INTEGER", nullable: false),
                UnitCode = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                Specification = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EngineeringItems", x => x.Id);
                table.CheckConstraint("CK_UmiMomEngineeringItem_Code", "length(trim(Code)) > 0");
                table.ForeignKey("FK_EngineeringItems_Projects_ProjectId", x => x.ProjectId, "Projects", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "EngineeringBoms",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                ProductItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                OutputQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                EffectiveFrom = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Status = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ApprovedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EngineeringBoms", x => x.Id);
                table.CheckConstraint("CK_UmiMomEngineeringBom_OutputQuantity", "CAST([OutputQuantity] AS NUMERIC) > 0");
                table.ForeignKey("FK_EngineeringBoms_EngineeringItems_ProductItemId", x => x.ProductItemId, "EngineeringItems", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_EngineeringBoms_Projects_ProjectId", x => x.ProjectId, "Projects", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "EngineeringBomLines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BomId = table.Column<Guid>(type: "TEXT", nullable: false),
                ComponentItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                QuantityPerOutput = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                ScrapAllowancePercent = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                Sequence = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EngineeringBomLines", x => x.Id);
                table.CheckConstraint("CK_UmiMomEngineeringBomLine_Quantity", "CAST([QuantityPerOutput] AS NUMERIC) > 0");
                table.CheckConstraint("CK_UmiMomEngineeringBomLine_Scrap", "CAST([ScrapAllowancePercent] AS NUMERIC) >= 0 AND CAST([ScrapAllowancePercent] AS NUMERIC) <= 100");
                table.CheckConstraint("CK_UmiMomEngineeringBomLine_Sequence", "[Sequence] >= 1");
                table.ForeignKey("FK_EngineeringBomLines_EngineeringBoms_BomId", x => x.BomId, "EngineeringBoms", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_EngineeringBomLines_EngineeringItems_ComponentItemId", x => x.ComponentItemId, "EngineeringItems", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_EngineeringItems_ProjectId_Code", "EngineeringItems", new[] { "ProjectId", "Code" }, unique: true);
        migrationBuilder.CreateIndex("IX_EngineeringBoms_ProjectId_ProductItemId_Version", "EngineeringBoms", new[] { "ProjectId", "ProductItemId", "Version" }, unique: true);
        migrationBuilder.CreateIndex("IX_EngineeringBoms_ProjectId_ProductItemId_EffectiveFrom_Status", "EngineeringBoms", new[] { "ProjectId", "ProductItemId", "EffectiveFrom", "Status" });
        migrationBuilder.CreateIndex("IX_EngineeringBoms_ProductItemId", "EngineeringBoms", "ProductItemId");
        migrationBuilder.CreateIndex("IX_EngineeringBomLines_BomId_Sequence", "EngineeringBomLines", new[] { "BomId", "Sequence" }, unique: true);
        migrationBuilder.CreateIndex("IX_EngineeringBomLines_BomId_ComponentItemId", "EngineeringBomLines", new[] { "BomId", "ComponentItemId" }, unique: true);
        migrationBuilder.CreateIndex("IX_EngineeringBomLines_ComponentItemId", "EngineeringBomLines", "ComponentItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "EngineeringBomLines");
        migrationBuilder.DropTable(name: "EngineeringBoms");
        migrationBuilder.DropTable(name: "EngineeringItems");
    }
}
