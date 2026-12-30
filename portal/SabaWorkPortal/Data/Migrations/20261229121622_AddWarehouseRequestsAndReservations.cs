using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseRequestsAndReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InventoryRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RequestNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    WarehouseLocationId = table.Column<int>(type: "int", nullable: false),
                    RequesterUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    RequiredByDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReviewComment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryRequests", x => x.Id);
                    table.UniqueConstraint("AK_InventoryRequests_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_InventoryRequests_WarehouseLocations_CompanyId_WarehouseLocationId",
                        columns: x => new { x.CompanyId, x.WarehouseLocationId },
                        principalTable: "WarehouseLocations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryRequestLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    InventoryRequestId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    RequestedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryRequestLines", x => x.Id);
                    table.UniqueConstraint("AK_InventoryRequestLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_InventoryRequestLines_Quantity_Positive", "[RequestedQuantity] > (0)");
                    table.ForeignKey(
                        name: "FK_InventoryRequestLines_InventoryItems_CompanyId_InventoryItemId",
                        columns: x => new { x.CompanyId, x.InventoryItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryRequestLines_InventoryRequests_CompanyId_InventoryRequestId",
                        columns: x => new { x.CompanyId, x.InventoryRequestId },
                        principalTable: "InventoryRequests",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InventoryReservations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    InventoryRequestId = table.Column<int>(type: "int", nullable: false),
                    InventoryRequestLineId = table.Column<int>(type: "int", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    WarehouseLocationId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ReleasedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReservedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReleasedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConsumedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryReservations", x => x.Id);
                    table.UniqueConstraint("AK_InventoryReservations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_InventoryReservations_Quantity_Positive", "[Quantity] > (0)");
                    table.ForeignKey(
                        name: "FK_InventoryReservations_InventoryItems_CompanyId_InventoryItemId",
                        columns: x => new { x.CompanyId, x.InventoryItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryReservations_InventoryRequestLines_CompanyId_InventoryRequestLineId",
                        columns: x => new { x.CompanyId, x.InventoryRequestLineId },
                        principalTable: "InventoryRequestLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryReservations_InventoryRequests_CompanyId_InventoryRequestId",
                        columns: x => new { x.CompanyId, x.InventoryRequestId },
                        principalTable: "InventoryRequests",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryReservations_WarehouseLocations_CompanyId_WarehouseLocationId",
                        columns: x => new { x.CompanyId, x.WarehouseLocationId },
                        principalTable: "WarehouseLocations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryRequestLines_CompanyId_InventoryItemId",
                table: "InventoryRequestLines",
                columns: new[] { "CompanyId", "InventoryItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryRequestLines_CompanyId_InventoryRequestId_InventoryItemId",
                table: "InventoryRequestLines",
                columns: new[] { "CompanyId", "InventoryRequestId", "InventoryItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryRequestLines_CompanyId_InventoryRequestId_LineNumber",
                table: "InventoryRequestLines",
                columns: new[] { "CompanyId", "InventoryRequestId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryRequests_CompanyId_RequestNumber",
                table: "InventoryRequests",
                columns: new[] { "CompanyId", "RequestNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryRequests_CompanyId_WarehouseLocationId",
                table: "InventoryRequests",
                columns: new[] { "CompanyId", "WarehouseLocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_CompanyId_InventoryItemId_WarehouseLocationId_Status",
                table: "InventoryReservations",
                columns: new[] { "CompanyId", "InventoryItemId", "WarehouseLocationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_CompanyId_InventoryRequestId",
                table: "InventoryReservations",
                columns: new[] { "CompanyId", "InventoryRequestId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_CompanyId_InventoryRequestLineId",
                table: "InventoryReservations",
                columns: new[] { "CompanyId", "InventoryRequestLineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_CompanyId_WarehouseLocationId",
                table: "InventoryReservations",
                columns: new[] { "CompanyId", "WarehouseLocationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventoryReservations");

            migrationBuilder.DropTable(
                name: "InventoryRequestLines");

            migrationBuilder.DropTable(
                name: "InventoryRequests");
        }
    }
}
