using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSnapshotTargetMapping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TargetKey",
                table: "ExternalDataSnapshots",
                type: "TEXT",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Truncated",
                table: "ExternalDataSnapshots",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_ExternalDataSnapshots_ConnectorProfileId_TargetKey_ImportedAtUtc",
                table: "ExternalDataSnapshots",
                columns: new[] { "ConnectorProfileId", "TargetKey", "ImportedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ExternalDataSnapshots_ConnectorProfileId_TargetKey_ImportedAtUtc",
                table: "ExternalDataSnapshots");

            migrationBuilder.DropColumn(
                name: "TargetKey",
                table: "ExternalDataSnapshots");

            migrationBuilder.DropColumn(
                name: "Truncated",
                table: "ExternalDataSnapshots");
        }
    }
}
