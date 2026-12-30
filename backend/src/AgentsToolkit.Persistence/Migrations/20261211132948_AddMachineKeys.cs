using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMachineKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_default_accounts_accounts_account_id",
                table: "default_accounts");

            migrationBuilder.DropPrimaryKey(
                name: "pk_tile_looks",
                table: "tile_looks");

            migrationBuilder.DropPrimaryKey(
                name: "pk_pinned_sessions",
                table: "pinned_sessions");

            migrationBuilder.DropPrimaryKey(
                name: "pk_launch_methods",
                table: "launch_methods");

            migrationBuilder.DropIndex(
                name: "ix_default_accounts_account_id",
                table: "default_accounts");

            migrationBuilder.AddColumn<string>(
                name: "machine_id",
                table: "tile_looks",
                type: "TEXT",
                nullable: false,
                defaultValue: "local");

            migrationBuilder.AddColumn<string>(
                name: "machine_id",
                table: "pinned_sessions",
                type: "TEXT",
                nullable: false,
                defaultValue: "local");

            migrationBuilder.AddColumn<string>(
                name: "machine_id",
                table: "launch_methods",
                type: "TEXT",
                nullable: false,
                defaultValue: "local");

            migrationBuilder.AddColumn<string>(
                name: "machine_id",
                table: "default_accounts",
                type: "TEXT",
                nullable: false,
                defaultValue: "local");

            migrationBuilder.AddPrimaryKey(
                name: "pk_tile_looks",
                table: "tile_looks",
                columns: new[] { "machine_id", "account_id" });

            migrationBuilder.AddPrimaryKey(
                name: "pk_pinned_sessions",
                table: "pinned_sessions",
                columns: new[] { "machine_id", "session_id" });

            migrationBuilder.AddPrimaryKey(
                name: "pk_launch_methods",
                table: "launch_methods",
                columns: new[] { "agent", "machine_id", "account_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "pk_tile_looks",
                table: "tile_looks");

            migrationBuilder.DropPrimaryKey(
                name: "pk_pinned_sessions",
                table: "pinned_sessions");

            migrationBuilder.DropPrimaryKey(
                name: "pk_launch_methods",
                table: "launch_methods");

            migrationBuilder.DropColumn(
                name: "machine_id",
                table: "tile_looks");

            migrationBuilder.DropColumn(
                name: "machine_id",
                table: "pinned_sessions");

            migrationBuilder.DropColumn(
                name: "machine_id",
                table: "launch_methods");

            migrationBuilder.DropColumn(
                name: "machine_id",
                table: "default_accounts");

            migrationBuilder.AddPrimaryKey(
                name: "pk_tile_looks",
                table: "tile_looks",
                column: "account_id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_pinned_sessions",
                table: "pinned_sessions",
                column: "session_id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_launch_methods",
                table: "launch_methods",
                columns: new[] { "agent", "account_id" });

            migrationBuilder.CreateIndex(
                name: "ix_default_accounts_account_id",
                table: "default_accounts",
                column: "account_id");

            migrationBuilder.AddForeignKey(
                name: "fk_default_accounts_accounts_account_id",
                table: "default_accounts",
                column: "account_id",
                principalTable: "accounts",
                principalColumn: "account_id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
