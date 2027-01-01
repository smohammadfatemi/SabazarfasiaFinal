using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectComfarImports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProjectComfarImports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ProjectCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ProjectName = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ProjectStart = table.Column<DateOnly>(type: "date", nullable: false),
                    ProjectFinish = table.Column<DateOnly>(type: "date", nullable: false),
                    SchemaVersion = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    PayloadSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PackageJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TotalFixedInvestment = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WorkingCapital = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalOperatingCosts = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalRevenue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Npv = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Irr = table.Column<decimal>(type: "decimal(18,8)", precision: 18, scale: 8, nullable: true),
                    Mirr = table.Column<decimal>(type: "decimal(18,8)", precision: 18, scale: 8, nullable: true),
                    DiscountRate = table.Column<decimal>(type: "decimal(18,8)", precision: 18, scale: 8, nullable: false),
                    PaybackPeriodYears = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    MinimumDscr = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    CashFlowYearCount = table.Column<int>(type: "int", nullable: false),
                    CostLineCount = table.Column<int>(type: "int", nullable: false),
                    ActivityMappingCount = table.Column<int>(type: "int", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ImportedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectComfarImports", x => x.Id);
                    table.UniqueConstraint("AK_ProjectComfarImports_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ProjectComfarImports_NonNegativeTotals", "[TotalFixedInvestment] >= 0 AND [WorkingCapital] >= 0 AND [TotalOperatingCosts] >= 0 AND [TotalRevenue] >= 0 AND [DiscountRate] >= 0 AND [DiscountRate] <= 1 AND [CashFlowYearCount] >= 0 AND [CostLineCount] >= 0 AND [ActivityMappingCount] >= 0");
                    table.ForeignKey(
                        name: "FK_ProjectComfarImports_Projects_CompanyId_ProjectId",
                        columns: x => new { x.CompanyId, x.ProjectId },
                        principalTable: "Projects",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectComfarImports_CompanyId_ProjectId_ImportedAtUtc",
                table: "ProjectComfarImports",
                columns: new[] { "CompanyId", "ProjectId", "ImportedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectComfarImports_CompanyId_ProjectId_IsCurrent",
                table: "ProjectComfarImports",
                columns: new[] { "CompanyId", "ProjectId", "IsCurrent" },
                unique: true,
                filter: "[IsCurrent] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectComfarImports");
        }
    }
}
