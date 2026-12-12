using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProcurementRfqAndQuotations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProcurementRfqs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RfqNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    PurchaseRequestId = table.Column<int>(type: "int", nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClosingAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EvaluatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    EvaluatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EvaluationComment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementRfqs", x => x.Id);
                    table.UniqueConstraint("AK_ProcurementRfqs_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProcurementRfqs_PurchaseRequests_CompanyId_PurchaseRequestId",
                        columns: x => new { x.CompanyId, x.PurchaseRequestId },
                        principalTable: "PurchaseRequests",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcurementQuotations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RfqId = table.Column<int>(type: "int", nullable: false),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    QuotationNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementQuotations", x => x.Id);
                    table.UniqueConstraint("AK_ProcurementQuotations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProcurementQuotations_ProcurementRfqs_CompanyId_RfqId",
                        columns: x => new { x.CompanyId, x.RfqId },
                        principalTable: "ProcurementRfqs",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementQuotations_ProcurementSuppliers_CompanyId_SupplierId",
                        columns: x => new { x.CompanyId, x.SupplierId },
                        principalTable: "ProcurementSuppliers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcurementRfqInvitations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RfqId = table.Column<int>(type: "int", nullable: false),
                    SupplierId = table.Column<int>(type: "int", nullable: false),
                    InvitedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    InvitedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementRfqInvitations", x => x.Id);
                    table.UniqueConstraint("AK_ProcurementRfqInvitations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProcurementRfqInvitations_ProcurementRfqs_CompanyId_RfqId",
                        columns: x => new { x.CompanyId, x.RfqId },
                        principalTable: "ProcurementRfqs",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProcurementRfqInvitations_ProcurementSuppliers_CompanyId_SupplierId",
                        columns: x => new { x.CompanyId, x.SupplierId },
                        principalTable: "ProcurementSuppliers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcurementQuotationLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    PurchaseRequestLineId = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    LeadTimeDays = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    TechnicalDeviation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementQuotationLines", x => x.Id);
                    table.UniqueConstraint("AK_ProcurementQuotationLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProcurementQuotationLines_ProcurementQuotations_CompanyId_QuotationId",
                        columns: x => new { x.CompanyId, x.QuotationId },
                        principalTable: "ProcurementQuotations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProcurementQuotationLines_PurchaseRequestLines_CompanyId_PurchaseRequestLineId",
                        columns: x => new { x.CompanyId, x.PurchaseRequestLineId },
                        principalTable: "PurchaseRequestLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementQuotationLines_CompanyId_PurchaseRequestLineId",
                table: "ProcurementQuotationLines",
                columns: new[] { "CompanyId", "PurchaseRequestLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementQuotationLines_CompanyId_QuotationId_PurchaseRequestLineId",
                table: "ProcurementQuotationLines",
                columns: new[] { "CompanyId", "QuotationId", "PurchaseRequestLineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementQuotations_CompanyId_RfqId_SupplierId",
                table: "ProcurementQuotations",
                columns: new[] { "CompanyId", "RfqId", "SupplierId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementQuotations_CompanyId_SupplierId",
                table: "ProcurementQuotations",
                columns: new[] { "CompanyId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementRfqInvitations_CompanyId_RfqId_SupplierId",
                table: "ProcurementRfqInvitations",
                columns: new[] { "CompanyId", "RfqId", "SupplierId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementRfqInvitations_CompanyId_SupplierId",
                table: "ProcurementRfqInvitations",
                columns: new[] { "CompanyId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementRfqs_CompanyId_PurchaseRequestId",
                table: "ProcurementRfqs",
                columns: new[] { "CompanyId", "PurchaseRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementRfqs_CompanyId_RfqNumber",
                table: "ProcurementRfqs",
                columns: new[] { "CompanyId", "RfqNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProcurementQuotationLines");

            migrationBuilder.DropTable(
                name: "ProcurementRfqInvitations");

            migrationBuilder.DropTable(
                name: "ProcurementQuotations");

            migrationBuilder.DropTable(
                name: "ProcurementRfqs");
        }
    }
}
