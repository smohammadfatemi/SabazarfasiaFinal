using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExtendFinanceFixedAssetOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssetType",
                table: "FinanceFixedAssets",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConditionCode",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "FinanceFixedAssets",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EffectiveAgeYears",
                table: "FinanceFixedAssets",
                type: "decimal(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InsurancePolicyNumber",
                table: "FinanceFixedAssets",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Manufacturer",
                table: "FinanceFixedAssets",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Model",
                table: "FinanceFixedAssets",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PersonnelId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceNumber",
                table: "FinanceFixedAssets",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SizeDescription",
                table: "FinanceFixedAssets",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "UseDate",
                table: "FinanceFixedAssets",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FinanceAssetLocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ParentLocationId = table.Column<int>(type: "int", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    C1 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    C2 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    C3 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    C4 = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceAssetLocations", x => x.Id);
                    table.UniqueConstraint("AK_FinanceAssetLocations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_FinanceAssetLocations_Level", "[Level] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_FinanceAssetLocations_FinanceAssetLocations_CompanyId_ParentLocationId",
                        columns: x => new { x.CompanyId, x.ParentLocationId },
                        principalTable: "FinanceAssetLocations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceAssetPersonnels",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PersonnelNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Department = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PhoneExtension = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceAssetPersonnels", x => x.Id);
                    table.UniqueConstraint("AK_FinanceAssetPersonnels_CompanyId_Id", x => new { x.CompanyId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "FinanceFixedAssetParts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    AssetId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AcquisitionCost = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    AccumulatedDepreciation = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceFixedAssetParts", x => x.Id);
                    table.UniqueConstraint("AK_FinanceFixedAssetParts_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceFixedAssetParts_FinanceFixedAssets_CompanyId_AssetId",
                        columns: x => new { x.CompanyId, x.AssetId },
                        principalTable: "FinanceFixedAssets",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceFixedAssetOperations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    AssetId = table.Column<int>(type: "int", nullable: false),
                    OperationType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OperationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FromLocationId = table.Column<int>(type: "int", nullable: true),
                    ToLocationId = table.Column<int>(type: "int", nullable: true),
                    FromPersonnelId = table.Column<int>(type: "int", nullable: true),
                    ToPersonnelId = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    DocumentNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceFixedAssetOperations", x => x.Id);
                    table.UniqueConstraint("AK_FinanceFixedAssetOperations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceFixedAssetOperations_FinanceAssetLocations_CompanyId_FromLocationId",
                        columns: x => new { x.CompanyId, x.FromLocationId },
                        principalTable: "FinanceAssetLocations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceFixedAssetOperations_FinanceAssetLocations_CompanyId_ToLocationId",
                        columns: x => new { x.CompanyId, x.ToLocationId },
                        principalTable: "FinanceAssetLocations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceFixedAssetOperations_FinanceAssetPersonnels_CompanyId_FromPersonnelId",
                        columns: x => new { x.CompanyId, x.FromPersonnelId },
                        principalTable: "FinanceAssetPersonnels",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceFixedAssetOperations_FinanceAssetPersonnels_CompanyId_ToPersonnelId",
                        columns: x => new { x.CompanyId, x.ToPersonnelId },
                        principalTable: "FinanceAssetPersonnels",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceFixedAssetOperations_FinanceFixedAssets_CompanyId_AssetId",
                        columns: x => new { x.CompanyId, x.AssetId },
                        principalTable: "FinanceFixedAssets",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_LocationId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "LocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_PersonnelId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "PersonnelId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetLocations_CompanyId_Code",
                table: "FinanceAssetLocations",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetLocations_CompanyId_ParentLocationId",
                table: "FinanceAssetLocations",
                columns: new[] { "CompanyId", "ParentLocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetPersonnels_CompanyId_Code",
                table: "FinanceAssetPersonnels",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetPersonnels_CompanyId_PersonnelNumber",
                table: "FinanceAssetPersonnels",
                columns: new[] { "CompanyId", "PersonnelNumber" },
                unique: true,
                filter: "[PersonnelNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssetOperations_CompanyId_AssetId_OperationDate",
                table: "FinanceFixedAssetOperations",
                columns: new[] { "CompanyId", "AssetId", "OperationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssetOperations_CompanyId_FromLocationId",
                table: "FinanceFixedAssetOperations",
                columns: new[] { "CompanyId", "FromLocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssetOperations_CompanyId_FromPersonnelId",
                table: "FinanceFixedAssetOperations",
                columns: new[] { "CompanyId", "FromPersonnelId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssetOperations_CompanyId_ToLocationId",
                table: "FinanceFixedAssetOperations",
                columns: new[] { "CompanyId", "ToLocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssetOperations_CompanyId_ToPersonnelId",
                table: "FinanceFixedAssetOperations",
                columns: new[] { "CompanyId", "ToPersonnelId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssetParts_CompanyId_AssetId_Code",
                table: "FinanceFixedAssetParts",
                columns: new[] { "CompanyId", "AssetId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetLocations_CompanyId_LocationId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "LocationId" },
                principalTable: "FinanceAssetLocations",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetPersonnels_CompanyId_PersonnelId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "PersonnelId" },
                principalTable: "FinanceAssetPersonnels",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetLocations_CompanyId_LocationId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetPersonnels_CompanyId_PersonnelId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropTable(
                name: "FinanceFixedAssetOperations");

            migrationBuilder.DropTable(
                name: "FinanceFixedAssetParts");

            migrationBuilder.DropTable(
                name: "FinanceAssetLocations");

            migrationBuilder.DropTable(
                name: "FinanceAssetPersonnels");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_LocationId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_PersonnelId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "AssetType",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "ConditionCode",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "EffectiveAgeYears",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "InsurancePolicyNumber",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "Manufacturer",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "Model",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "PersonnelId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "ReferenceNumber",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "SizeDescription",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "UseDate",
                table: "FinanceFixedAssets");
        }
    }
}
