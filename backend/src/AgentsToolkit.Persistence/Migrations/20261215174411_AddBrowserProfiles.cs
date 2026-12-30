using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <summary>
    ///     Schema 9: browser_profiles, the browser profile chosen for a subscription (docs/chrome-profiles/PLAN.md).
    /// </summary>
    public partial class AddBrowserProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "browser_profiles",
                columns: table => new
                {
                    machine_id = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "local"),
                    account_id = table.Column<string>(type: "TEXT", nullable: false),
                    browser = table.Column<string>(type: "TEXT", nullable: false),
                    folder = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_browser_profiles", x => new { x.machine_id, x.account_id });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "browser_profiles");
        }
    }
}
