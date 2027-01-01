using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddForeignCustomsDeclarationLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ForeignCustomsDeclarationLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ForeignCustomsDeclarationId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    HsCode = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    GoodsDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CountryOfOrigin = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NetWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    GrossWeightKg = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    DeclaredValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForeignCustomsDeclarationLines", x => x.Id);
                    table.UniqueConstraint("AK_ForeignCustomsDeclarationLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ForeignCustomsDeclarationLines_Quantity", "[Quantity] > 0");
                    table.CheckConstraint("CK_ForeignCustomsDeclarationLines_Value", "[DeclaredValue] >= 0");
                    table.CheckConstraint("CK_ForeignCustomsDeclarationLines_Weights", "[NetWeightKg] >= 0 AND [GrossWeightKg] >= [NetWeightKg]");
                    table.ForeignKey(
                        name: "FK_ForeignCustomsDeclarationLines_ForeignCustomsDeclarations_CompanyId_ForeignCustomsDeclarationId",
                        columns: x => new { x.CompanyId, x.ForeignCustomsDeclarationId },
                        principalTable: "ForeignCustomsDeclarations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignCustomsDeclarationLines_CompanyId_ForeignCustomsDeclarationId_LineNumber",
                table: "ForeignCustomsDeclarationLines",
                columns: new[] { "CompanyId", "ForeignCustomsDeclarationId", "LineNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ForeignCustomsDeclarationLines");
        }
    }
}
