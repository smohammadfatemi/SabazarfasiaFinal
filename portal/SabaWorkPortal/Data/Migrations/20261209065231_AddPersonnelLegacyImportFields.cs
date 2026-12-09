using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonnelLegacyImportFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "Personnel",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmploymentStatusConfirmed",
                table: "Personnel",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EmploymentType",
                table: "Personnel",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalEmployeeCode",
                table: "Personnel",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExternalRecordId",
                table: "Personnel",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalSource",
                table: "Personnel",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FatherName",
                table: "Personnel",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HomeAddress",
                table: "Personnel",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MobilePhone",
                table: "Personnel",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NationalCode",
                table: "Personnel",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalEmail",
                table: "Personnel",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Personnel_CompanyId_ExternalSource_ExternalEmployeeCode",
                table: "Personnel",
                columns: new[] { "CompanyId", "ExternalSource", "ExternalEmployeeCode" },
                unique: true,
                filter: "[ExternalSource] IS NOT NULL AND [ExternalEmployeeCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Personnel_CompanyId_ExternalSource_ExternalRecordId",
                table: "Personnel",
                columns: new[] { "CompanyId", "ExternalSource", "ExternalRecordId" },
                unique: true,
                filter: "[ExternalSource] IS NOT NULL AND [ExternalRecordId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Personnel_CompanyId_ExternalSource_ExternalEmployeeCode",
                table: "Personnel");

            migrationBuilder.DropIndex(
                name: "IX_Personnel_CompanyId_ExternalSource_ExternalRecordId",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "EmploymentStatusConfirmed",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "EmploymentType",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "ExternalEmployeeCode",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "ExternalRecordId",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "ExternalSource",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "FatherName",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "HomeAddress",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "MobilePhone",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "NationalCode",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "PersonalEmail",
                table: "Personnel");
        }
    }
}
