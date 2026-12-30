using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAgentSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "agents_open_sessions",
                table: "general_settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "agents_run_headless",
                table: "general_settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "agents_open_sessions",
                table: "general_settings");

            migrationBuilder.DropColumn(
                name: "agents_run_headless",
                table: "general_settings");
        }
    }
}
