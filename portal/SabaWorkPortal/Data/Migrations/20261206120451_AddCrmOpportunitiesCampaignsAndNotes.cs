using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <summary>
    /// Compatibility marker retained for databases that recorded this consolidated migration.
    /// The canonical schema is created by the original AddCrmOpportunities, AddCrmCampaigns,
    /// and AddPortalNotes migrations that precede this marker.
    /// </summary>
    public partial class AddCrmOpportunitiesCampaignsAndNotes : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty. Do not recreate tables already owned by the three original migrations.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty. The three original migrations own the corresponding Down operations.
        }
    }
}
