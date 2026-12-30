using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAgentTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "agents_send_prompts",
                table: "general_settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "agent_tokens",
                columns: table => new
                {
                    token_id = table.Column<string>(type: "TEXT", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    secret = table.Column<string>(type: "TEXT", nullable: false),
                    open_sessions = table.Column<bool>(type: "INTEGER", nullable: false),
                    send_prompts = table.Column<bool>(type: "INTEGER", nullable: false),
                    run_headless = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_agent_tokens", x => x.token_id);
                });

            migrationBuilder.CreateTable(
                name: "agent_token_subscriptions",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    account_id = table.Column<string>(type: "TEXT", nullable: false),
                    token_id = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_agent_token_subscriptions", x => x.id);
                    table.ForeignKey(
                        name: "fk_agent_token_subscriptions_agent_tokens_token_id",
                        column: x => x.token_id,
                        principalTable: "agent_tokens",
                        principalColumn: "token_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_agent_token_subscriptions_token_id",
                table: "agent_token_subscriptions",
                column: "token_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_token_subscriptions");

            migrationBuilder.DropTable(
                name: "agent_tokens");

            migrationBuilder.DropColumn(
                name: "agents_send_prompts",
                table: "general_settings");
        }
    }
}
