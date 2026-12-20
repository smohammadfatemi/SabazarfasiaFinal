using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReadOnlyExternalSqlServerConnectors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExternalConnectorProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Provider = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ServerName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    DatabaseName = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    DefaultSchema = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    SecretReference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    AllowedObjectsJson = table.Column<string>(type: "TEXT", nullable: false),
                    Enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastTestedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalConnectorProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExternalDataSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ConnectorProfileId = table.Column<int>(type: "INTEGER", nullable: false),
                    SourceSchema = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    SourceTable = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    RequestedColumnsJson = table.Column<string>(type: "TEXT", nullable: false),
                    RowCount = table.Column<int>(type: "INTEGER", nullable: false),
                    RowsJson = table.Column<string>(type: "TEXT", nullable: false),
                    SnapshotHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalDataSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExternalDataSnapshots_ExternalConnectorProfiles_ConnectorProfileId",
                        column: x => x.ConnectorProfileId,
                        principalTable: "ExternalConnectorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExternalConnectorProfiles_Name",
                table: "ExternalConnectorProfiles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExternalDataSnapshots_ConnectorProfileId_ImportedAtUtc",
                table: "ExternalDataSnapshots",
                columns: new[] { "ConnectorProfileId", "ImportedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExternalDataSnapshots");

            migrationBuilder.DropTable(
                name: "ExternalConnectorProfiles");
        }
    }
}
