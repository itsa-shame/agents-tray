using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SubscriptionFolders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The setup tokens go: a Claude subscription that had one keeps its row and becomes one with a folder of
            // its own, signed in there later. Each agent's master is marked (none yet: the main one is).
            migrationBuilder.DropColumn(
                name: "protected_token",
                table: "accounts");

            migrationBuilder.AddColumn<bool>(
                name: "is_master",
                table: "accounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_master",
                table: "accounts");

            migrationBuilder.AddColumn<string>(
                name: "protected_token",
                table: "accounts",
                type: "TEXT",
                nullable: true);
        }
    }
}
