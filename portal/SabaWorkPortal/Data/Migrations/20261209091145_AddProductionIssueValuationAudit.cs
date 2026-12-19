using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductionIssueValuationAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ValuationLayerDetailsJson",
                table: "ProductionMaterialIssues",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ValuationMethod",
                table: "ProductionMaterialIssues",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ValuationLayerDetailsJson",
                table: "ProductionMaterialIssues");

            migrationBuilder.DropColumn(
                name: "ValuationMethod",
                table: "ProductionMaterialIssues");
        }
    }
}
