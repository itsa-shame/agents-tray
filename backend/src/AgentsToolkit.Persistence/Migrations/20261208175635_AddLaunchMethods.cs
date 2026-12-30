using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLaunchMethods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "launch_app",
                table: "general_settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "launch_methods",
                columns: table => new
                {
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    account_id = table.Column<string>(type: "TEXT", nullable: false),
                    app_id = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_launch_methods", x => new { x.agent, x.account_id });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "launch_methods");

            migrationBuilder.DropColumn(
                name: "launch_app",
                table: "general_settings");
        }
    }
}
