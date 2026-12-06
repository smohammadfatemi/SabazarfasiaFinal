using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261206100000_AddStructuredTicketTransitions")]
public partial class AddStructuredTicketTransitions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "PreviousValue", table: "ActivityLogs", type: "nvarchar(max)", nullable: true);
        migrationBuilder.AddColumn<string>(name: "NewValue", table: "ActivityLogs", type: "nvarchar(max)", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "PreviousValue", table: "ActivityLogs");
        migrationBuilder.DropColumn(name: "NewValue", table: "ActivityLogs");
    }
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]