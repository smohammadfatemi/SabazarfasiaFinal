using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyIntegrationConnections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanyIntegrationConnections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Host = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Port = table.Column<int>(type: "int", nullable: false),
                    UseTls = table.Column<bool>(type: "bit", nullable: false),
                    BaseDistinguishedName = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    UserPrincipalSuffix = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    EndpointUrl = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: true),
                    AuthMode = table.Column<int>(type: "int", nullable: false),
                    ProtectedSecret = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LastTestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastTestSucceeded = table.Column<bool>(type: "bit", nullable: true),
                    LastTestSummary = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyIntegrationConnections", x => x.Id);
                    table.CheckConstraint("CK_CompanyIntegrationConnections_Port", "[Port] >= (1) AND [Port] <= (65535)");
                    table.ForeignKey(
                        name: "FK_CompanyIntegrationConnections_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyIntegrationConnections_CompanyId_Kind_IsEnabled",
                table: "CompanyIntegrationConnections",
                columns: new[] { "CompanyId", "Kind", "IsEnabled" });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyIntegrationConnections_CompanyId_Name",
                table: "CompanyIntegrationConnections",
                columns: new[] { "CompanyId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanyIntegrationConnections");
        }
    }
}
