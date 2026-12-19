using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExtendMaintenanceAssetAndPlanData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RequiredSkill",
                table: "MaintenancePlans",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequiredTools",
                table: "MaintenancePlans",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SafetyRequirements",
                table: "MaintenancePlans",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CapacityUnit",
                table: "MaintenanceAssets",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "InstalledAtUtc",
                table: "MaintenanceAssets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ManualReference",
                table: "MaintenanceAssets",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RatedCapacity",
                table: "MaintenanceAssets",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WarrantyEndsAtUtc",
                table: "MaintenanceAssets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WarrantyReference",
                table: "MaintenanceAssets",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceAssets_CompanyId_ParentAssetId",
                table: "MaintenanceAssets",
                columns: new[] { "CompanyId", "ParentAssetId" });

            migrationBuilder.AddForeignKey(
                name: "FK_MaintenanceAssets_MaintenanceAssets_CompanyId_ParentAssetId",
                table: "MaintenanceAssets",
                columns: new[] { "CompanyId", "ParentAssetId" },
                principalTable: "MaintenanceAssets",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MaintenanceAssets_MaintenanceAssets_CompanyId_ParentAssetId",
                table: "MaintenanceAssets");

            migrationBuilder.DropIndex(
                name: "IX_MaintenanceAssets_CompanyId_ParentAssetId",
                table: "MaintenanceAssets");

            migrationBuilder.DropColumn(
                name: "RequiredSkill",
                table: "MaintenancePlans");

            migrationBuilder.DropColumn(
                name: "RequiredTools",
                table: "MaintenancePlans");

            migrationBuilder.DropColumn(
                name: "SafetyRequirements",
                table: "MaintenancePlans");

            migrationBuilder.DropColumn(
                name: "CapacityUnit",
                table: "MaintenanceAssets");

            migrationBuilder.DropColumn(
                name: "InstalledAtUtc",
                table: "MaintenanceAssets");

            migrationBuilder.DropColumn(
                name: "ManualReference",
                table: "MaintenanceAssets");

            migrationBuilder.DropColumn(
                name: "RatedCapacity",
                table: "MaintenanceAssets");

            migrationBuilder.DropColumn(
                name: "WarrantyEndsAtUtc",
                table: "MaintenanceAssets");

            migrationBuilder.DropColumn(
                name: "WarrantyReference",
                table: "MaintenanceAssets");
        }
    }
}