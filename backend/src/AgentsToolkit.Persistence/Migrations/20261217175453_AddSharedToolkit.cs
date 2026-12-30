using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSharedToolkit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "shared_toolkit",
                table: "general_settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "shared_toolkit",
                table: "accounts",
                type: "INTEGER",
                nullable: false,
                // Every subscription of before is connected (docs/shared-toolkit/PLAN.md, U4).
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "shared_toolkit",
                table: "general_settings");

            migrationBuilder.DropColumn(
                name: "shared_toolkit",
                table: "accounts");
        }
    }
}
