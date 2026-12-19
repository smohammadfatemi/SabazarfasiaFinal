using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261205130000_AddCrmActivityTenantForeignKey")]
public partial class AddCrmActivityTenantForeignKey : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Refuse to apply the constraint if historical data already links an activity
        // to a customer outside its company. Do not silently rewrite or delete records.
        migrationBuilder.Sql("""
            IF EXISTS
            (
                SELECT 1
                FROM [CrmActivities] AS activity
                LEFT JOIN [CrmCustomers] AS customer
                    ON customer.[CompanyId] = activity.[CompanyId]
                   AND customer.[Id] = activity.[CustomerId]
                WHERE customer.[Id] IS NULL
            )
                THROW 51000, 'Cannot enforce CRM activity tenant ownership: orphaned or cross-company customer references exist in CrmActivities.', 1;
            """);

        migrationBuilder.AddUniqueConstraint(
            name: "AK_CrmActivities_CompanyId_Id",
            table: "CrmActivities",
            columns: new[] { "CompanyId", "Id" });

        migrationBuilder.AddForeignKey(
            name: "FK_CrmActivities_CrmCustomers_CompanyId_CustomerId",
            table: "CrmActivities",
            columns: new[] { "CompanyId", "CustomerId" },
            principalTable: "CrmCustomers",
            principalColumns: new[] { "CompanyId", "Id" },
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_CrmActivities_CrmCustomers_CompanyId_CustomerId",
            table: "CrmActivities");

        migrationBuilder.DropUniqueConstraint(
            name: "AK_CrmActivities_CompanyId_Id",
            table: "CrmActivities");
    }
}
