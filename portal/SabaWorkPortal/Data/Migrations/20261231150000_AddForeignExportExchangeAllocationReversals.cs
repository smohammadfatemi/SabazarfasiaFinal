using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261231150000_AddForeignExportExchangeAllocationReversals")]
public sealed class AddForeignExportExchangeAllocationReversals : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ForeignExportExchangeAllocations_CompanyId_CommitmentId_ReceiptDocumentId",
            table: "ForeignExportExchangeAllocations");

        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportExchangeAllocations_CompanyId_CommitmentId_ReceiptDocumentId",
            table: "ForeignExportExchangeAllocations",
            columns: new[] { "CompanyId", "CommitmentId", "ReceiptDocumentId" });

        migrationBuilder.CreateTable(
            name: "ForeignExportExchangeAllocationReversals",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                AllocationId = table.Column<int>(type: "int", nullable: false),
                ReversedAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ReversedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignExportExchangeAllocationReversals", x => x.Id);
                table.UniqueConstraint("AK_ForeignExportExchangeAllocationReversals_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey(
                    name: "FK_ForeignExportExchangeAllocationReversals_ForeignExportExchangeAllocations_CompanyId_AllocationId",
                    columns: x => new { x.CompanyId, x.AllocationId },
                    principalTable: "ForeignExportExchangeAllocations",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_ForeignExportExchangeAllocationReversals_Amount", "[ReversedAmount] > 0");
            });

        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportExchangeAllocationReversals_CompanyId_AllocationId_ReversedAtUtc",
            table: "ForeignExportExchangeAllocationReversals",
            columns: new[] { "CompanyId", "AllocationId", "ReversedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ForeignExportExchangeAllocationReversals");

        migrationBuilder.DropIndex(
            name: "IX_ForeignExportExchangeAllocations_CompanyId_CommitmentId_ReceiptDocumentId",
            table: "ForeignExportExchangeAllocations");

        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportExchangeAllocations_CompanyId_CommitmentId_ReceiptDocumentId",
            table: "ForeignExportExchangeAllocations",
            columns: new[] { "CompanyId", "CommitmentId", "ReceiptDocumentId" },
            unique: true);
    }
}
