using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    public partial class AddNativeSalesOrders : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SalesOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    OrderNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    QuotationId = table.Column<int>(type: "int", nullable: true),
                    Source = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    OrderDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RequestedDeliveryDateUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PaymentTerms = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DeliveryTerms = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GrandTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrders", x => x.Id);
                    table.UniqueConstraint("AK_SalesOrders_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey("FK_SalesOrders_CrmCustomers_CompanyId_CustomerId", x => new { x.CompanyId, x.CustomerId }, "CrmCustomers", new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Restrict);
                    table.ForeignKey("FK_SalesOrders_CrmQuotations_CompanyId_QuotationId", x => new { x.CompanyId, x.QuotationId }, "CrmQuotations", new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SalesOrderId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: true),
                    ProductCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ProductNameSnapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderLines", x => x.Id);
                    table.UniqueConstraint("AK_SalesOrderLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey("FK_SalesOrderLines_SalesOrders_CompanyId_SalesOrderId", x => new { x.CompanyId, x.SalesOrderId }, "SalesOrders", new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_SalesOrderLines_InventoryItems_CompanyId_InventoryItemId", x => new { x.CompanyId, x.InventoryItemId }, "InventoryItems", new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalesOrderEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SalesOrderId = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ActionKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesOrderEvents", x => x.Id);
                    table.ForeignKey("FK_SalesOrderEvents_SalesOrders_CompanyId_SalesOrderId", x => new { x.CompanyId, x.SalesOrderId }, "SalesOrders", new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_SalesOrders_CompanyId_OrderNumber", "SalesOrders", new[] { "CompanyId", "OrderNumber" }, unique: true);
            migrationBuilder.CreateIndex("IX_SalesOrders_CompanyId_Status_OrderDateUtc", "SalesOrders", new[] { "CompanyId", "Status", "OrderDateUtc" });
            migrationBuilder.CreateIndex("IX_SalesOrders_CompanyId_CustomerId", "SalesOrders", new[] { "CompanyId", "CustomerId" });
            migrationBuilder.CreateIndex("IX_SalesOrders_CompanyId_QuotationId", "SalesOrders", new[] { "CompanyId", "QuotationId" });
            migrationBuilder.CreateIndex("IX_SalesOrderLines_CompanyId_SalesOrderId_LineNumber", "SalesOrderLines", new[] { "CompanyId", "SalesOrderId", "LineNumber" }, unique: true);
            migrationBuilder.CreateIndex("IX_SalesOrderLines_CompanyId_InventoryItemId", "SalesOrderLines", new[] { "CompanyId", "InventoryItemId" });
            migrationBuilder.CreateIndex("IX_SalesOrderEvents_CompanyId_SalesOrderId_OccurredAtUtc", "SalesOrderEvents", new[] { "CompanyId", "SalesOrderId", "OccurredAtUtc" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "SalesOrderEvents");
            migrationBuilder.DropTable(name: "SalesOrderLines");
            migrationBuilder.DropTable(name: "SalesOrders");
        }
    }
}