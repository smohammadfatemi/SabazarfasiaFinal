using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations;

[DbContext(typeof(UmiMomDbContext))]
[Migration("20261220200000_AddStandaloneWorkCentersAndRouting")]
public sealed class AddStandaloneWorkCentersAndRouting : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "WorkCenters",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                Code = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                AvailableMinutesPerShift = table.Column<int>(type: "INTEGER", nullable: false),
                ShiftsPerDay = table.Column<int>(type: "INTEGER", nullable: false),
                EfficiencyPercent = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WorkCenters", x => x.Id);
                table.CheckConstraint("CK_UmiMomWorkCenter_AvailableMinutes", "[AvailableMinutesPerShift] >= 1 AND [AvailableMinutesPerShift] <= 1440");
                table.CheckConstraint("CK_UmiMomWorkCenter_Shifts", "[ShiftsPerDay] >= 1 AND [ShiftsPerDay] <= 4");
                table.CheckConstraint("CK_UmiMomWorkCenter_Efficiency", "CAST([EfficiencyPercent] AS NUMERIC) >= 1 AND CAST([EfficiencyPercent] AS NUMERIC) <= 100");
                table.ForeignKey("FK_WorkCenters_Projects_ProjectId", x => x.ProjectId, "Projects", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RoutingOperations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                ProductItemId = table.Column<Guid>(type: "TEXT", nullable: false),
                WorkCenterId = table.Column<Guid>(type: "TEXT", nullable: false),
                Sequence = table.Column<int>(type: "INTEGER", nullable: false),
                OperationCode = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                OperationName = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                SetupMinutes = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                RunMinutesPerUnit = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                EffectiveFrom = table.Column<DateOnly>(type: "TEXT", nullable: false),
                EffectiveTo = table.Column<DateOnly>(type: "TEXT", nullable: true),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RoutingOperations", x => x.Id);
                table.CheckConstraint("CK_UmiMomRoutingOperation_Sequence", "[Sequence] >= 1");
                table.CheckConstraint("CK_UmiMomRoutingOperation_Setup", "CAST([SetupMinutes] AS NUMERIC) >= 0");
                table.CheckConstraint("CK_UmiMomRoutingOperation_Run", "CAST([RunMinutesPerUnit] AS NUMERIC) > 0");
                table.CheckConstraint("CK_UmiMomRoutingOperation_EffectiveRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                table.ForeignKey("FK_RoutingOperations_EngineeringItems_ProductItemId", x => x.ProductItemId, "EngineeringItems", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_RoutingOperations_Projects_ProjectId", x => x.ProjectId, "Projects", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_RoutingOperations_WorkCenters_WorkCenterId", x => x.WorkCenterId, "WorkCenters", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_WorkCenters_ProjectId_Code", "WorkCenters", new[] { "ProjectId", "Code" }, unique: true);
        migrationBuilder.CreateIndex("IX_RoutingOperations_ProductItemId", "RoutingOperations", "ProductItemId");
        migrationBuilder.CreateIndex("IX_RoutingOperations_WorkCenterId", "RoutingOperations", "WorkCenterId");
        migrationBuilder.CreateIndex("IX_RoutingOperations_ProjectId_ProductItemId_Sequence_EffectiveFrom",
            "RoutingOperations", new[] { "ProjectId", "ProductItemId", "Sequence", "EffectiveFrom" }, unique: true);
        migrationBuilder.CreateIndex("IX_RoutingOperations_ProjectId_ProductItemId_EffectiveFrom_IsActive",
            "RoutingOperations", new[] { "ProjectId", "ProductItemId", "EffectiveFrom", "IsActive" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "RoutingOperations");
        migrationBuilder.DropTable(name: "WorkCenters");
    }
}
