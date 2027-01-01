using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class MoadianInvoiceWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BuyerNationalId",
                table: "CrmCustomerProfiles",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "MoadianInvoiceSubmissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SalesOrderId = table.Column<int>(type: "int", nullable: false),
                    TaxId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ExternalUid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExternalStatus = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Article6Status = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    LastErrorCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LastErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastInquiryAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoadianInvoiceSubmissions", x => x.Id);
                    table.UniqueConstraint("AK_MoadianInvoiceSubmissions_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_MoadianInvoiceSubmissions_SalesOrders_CompanyId_SalesOrderId",
                        columns: x => new { x.CompanyId, x.SalesOrderId },
                        principalTable: "SalesOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MoadianProductMappings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StandardProductServiceId = table.Column<string>(type: "nvarchar(13)", maxLength: 13, nullable: false),
                    MeasurementUnitCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    VatRatePercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoadianProductMappings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MoadianInvoiceEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SubmissionId = table.Column<int>(type: "int", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PreviousStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                    NewStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ExternalUid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ErrorCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoadianInvoiceEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MoadianInvoiceEvents_MoadianInvoiceSubmissions_CompanyId_SubmissionId",
                        columns: x => new { x.CompanyId, x.SubmissionId },
                        principalTable: "MoadianInvoiceSubmissions",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MoadianInvoiceEvents_CompanyId_SubmissionId_OccurredAtUtc",
                table: "MoadianInvoiceEvents",
                columns: new[] { "CompanyId", "SubmissionId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MoadianInvoiceSubmissions_CompanyId_SalesOrderId",
                table: "MoadianInvoiceSubmissions",
                columns: new[] { "CompanyId", "SalesOrderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MoadianInvoiceSubmissions_CompanyId_Status_UpdatedAtUtc",
                table: "MoadianInvoiceSubmissions",
                columns: new[] { "CompanyId", "Status", "UpdatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MoadianInvoiceSubmissions_CompanyId_TaxId",
                table: "MoadianInvoiceSubmissions",
                columns: new[] { "CompanyId", "TaxId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MoadianProductMappings_CompanyId_ProductCode",
                table: "MoadianProductMappings",
                columns: new[] { "CompanyId", "ProductCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MoadianInvoiceEvents");

            migrationBuilder.DropTable(
                name: "MoadianProductMappings");

            migrationBuilder.DropTable(
                name: "MoadianInvoiceSubmissions");

            migrationBuilder.DropColumn(
                name: "BuyerNationalId",
                table: "CrmCustomerProfiles");
        }
    }
}
