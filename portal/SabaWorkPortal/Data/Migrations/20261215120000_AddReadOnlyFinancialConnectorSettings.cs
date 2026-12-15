using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;
namespace SabaWorkPortal.Data.Migrations;
[DbContext(typeof(PortalDbContext))]
[Migration("20261215120000_AddReadOnlyFinancialConnectorSettings")]
public partial class AddReadOnlyFinancialConnectorSettings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("DatabaseName", "CompanyIntegrationConnections", type: "nvarchar(128)", maxLength: 128, nullable: true);
        migrationBuilder.AddColumn<string>("SqlUsername", "CompanyIntegrationConnections", type: "nvarchar(128)", maxLength: 128, nullable: true);
        migrationBuilder.AddColumn<int>("ReadProfile", "CompanyIntegrationConnections", type: "int", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>("ReadIntervalSeconds", "CompanyIntegrationConnections", type: "int", nullable: false, defaultValue: 15);
        migrationBuilder.AddColumn<DateTime>("LastReadAtUtc", "CompanyIntegrationConnections", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<bool>("LastReadSucceeded", "CompanyIntegrationConnections", type: "bit", nullable: true);
        migrationBuilder.AddColumn<int>("LastReadRowCount", "CompanyIntegrationConnections", type: "int", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<string>("LastReadHash", "CompanyIntegrationConnections", type: "nvarchar(64)", maxLength: 64, nullable: true);
        migrationBuilder.AddColumn<string>("LastReadSummary", "CompanyIntegrationConnections", type: "nvarchar(600)", maxLength: 600, nullable: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("DatabaseName", "CompanyIntegrationConnections");
        migrationBuilder.DropColumn("SqlUsername", "CompanyIntegrationConnections");
        migrationBuilder.DropColumn("ReadProfile", "CompanyIntegrationConnections");
        migrationBuilder.DropColumn("ReadIntervalSeconds", "CompanyIntegrationConnections");
        migrationBuilder.DropColumn("LastReadAtUtc", "CompanyIntegrationConnections");
        migrationBuilder.DropColumn("LastReadSucceeded", "CompanyIntegrationConnections");
        migrationBuilder.DropColumn("LastReadRowCount", "CompanyIntegrationConnections");
        migrationBuilder.DropColumn("LastReadHash", "CompanyIntegrationConnections");
        migrationBuilder.DropColumn("LastReadSummary", "CompanyIntegrationConnections");
    }
}