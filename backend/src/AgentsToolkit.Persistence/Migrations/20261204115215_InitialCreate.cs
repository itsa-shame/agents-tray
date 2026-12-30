using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "accounts",
                columns: table => new
                {
                    account_id = table.Column<string>(type: "TEXT", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    is_main = table.Column<bool>(type: "INTEGER", nullable: false),
                    protected_token = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounts", x => x.account_id);
                });

            migrationBuilder.CreateTable(
                name: "agent_versions",
                columns: table => new
                {
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    install = table.Column<string>(type: "TEXT", nullable: true),
                    pinned = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_agent_versions", x => x.agent);
                });

            migrationBuilder.CreateTable(
                name: "general_settings",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false),
                    language = table.Column<string>(type: "TEXT", nullable: false),
                    terminal = table.Column<string>(type: "TEXT", nullable: false),
                    terminal_app = table.Column<string>(type: "TEXT", nullable: true),
                    default_agent = table.Column<string>(type: "TEXT", nullable: false),
                    pinned_folder = table.Column<string>(type: "TEXT", nullable: true),
                    last_folder = table.Column<string>(type: "TEXT", nullable: true),
                    subscription_view = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_general_settings", x => x.id);
                    table.CheckConstraint("ck_general_settings_single_row", "id = 1");
                });

            migrationBuilder.CreateTable(
                name: "history_folders",
                columns: table => new
                {
                    folder = table.Column<string>(type: "TEXT", nullable: false),
                    kind = table.Column<string>(type: "TEXT", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_history_folders", x => x.folder);
                    table.CheckConstraint("ck_history_folders_kind", "kind in ('pinned', 'hidden')");
                });

            migrationBuilder.CreateTable(
                name: "hotkeys",
                columns: table => new
                {
                    action = table.Column<string>(type: "TEXT", nullable: false),
                    hotkey = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hotkeys", x => x.action);
                });

            migrationBuilder.CreateTable(
                name: "launch_agents",
                columns: table => new
                {
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    default_config_id = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_launch_agents", x => x.agent);
                });

            migrationBuilder.CreateTable(
                name: "pinned_sessions",
                columns: table => new
                {
                    session_id = table.Column<string>(type: "TEXT", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    account_id = table.Column<string>(type: "TEXT", nullable: true),
                    title = table.Column<string>(type: "TEXT", nullable: false),
                    folder = table.Column<string>(type: "TEXT", nullable: false),
                    last_activity = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pinned_sessions", x => x.session_id);
                });

            migrationBuilder.CreateTable(
                name: "tile_looks",
                columns: table => new
                {
                    account_id = table.Column<string>(type: "TEXT", nullable: false),
                    hidden = table.Column<bool>(type: "INTEGER", nullable: false),
                    color = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tile_looks", x => x.account_id);
                });

            migrationBuilder.CreateTable(
                name: "default_accounts",
                columns: table => new
                {
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    account_id = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_default_accounts", x => x.agent);
                    table.ForeignKey(
                        name: "fk_default_accounts_accounts_account_id",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "launch_choices",
                columns: table => new
                {
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    account_id = table.Column<string>(type: "TEXT", nullable: false),
                    config_id = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_launch_choices", x => new { x.agent, x.account_id });
                    table.ForeignKey(
                        name: "fk_launch_choices_launch_agents_agent",
                        column: x => x.agent,
                        principalTable: "launch_agents",
                        principalColumn: "agent",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "launch_configs",
                columns: table => new
                {
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    config_id = table.Column<string>(type: "TEXT", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_launch_configs", x => new { x.agent, x.config_id });
                    table.ForeignKey(
                        name: "fk_launch_configs_launch_agents_agent",
                        column: x => x.agent,
                        principalTable: "launch_agents",
                        principalColumn: "agent",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "launch_arguments",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    flag = table.Column<string>(type: "TEXT", nullable: false),
                    value = table.Column<string>(type: "TEXT", nullable: true),
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    config_id = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_launch_arguments", x => x.id);
                    table.ForeignKey(
                        name: "fk_launch_arguments_launch_configs_agent_config_id",
                        columns: x => new { x.agent, x.config_id },
                        principalTable: "launch_configs",
                        principalColumns: new[] { "agent", "config_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "launch_variables",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    value = table.Column<string>(type: "TEXT", nullable: false),
                    agent = table.Column<string>(type: "TEXT", nullable: false),
                    config_id = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_launch_variables", x => x.id);
                    table.ForeignKey(
                        name: "fk_launch_variables_launch_configs_agent_config_id",
                        columns: x => new { x.agent, x.config_id },
                        principalTable: "launch_configs",
                        principalColumns: new[] { "agent", "config_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_default_accounts_account_id",
                table: "default_accounts",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "ix_launch_arguments_agent_config_id",
                table: "launch_arguments",
                columns: new[] { "agent", "config_id" });

            migrationBuilder.CreateIndex(
                name: "ix_launch_variables_agent_config_id",
                table: "launch_variables",
                columns: new[] { "agent", "config_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_versions");

            migrationBuilder.DropTable(
                name: "default_accounts");

            migrationBuilder.DropTable(
                name: "general_settings");

            migrationBuilder.DropTable(
                name: "history_folders");

            migrationBuilder.DropTable(
                name: "hotkeys");

            migrationBuilder.DropTable(
                name: "launch_arguments");

            migrationBuilder.DropTable(
                name: "launch_choices");

            migrationBuilder.DropTable(
                name: "launch_variables");

            migrationBuilder.DropTable(
                name: "pinned_sessions");

            migrationBuilder.DropTable(
                name: "tile_looks");

            migrationBuilder.DropTable(
                name: "accounts");

            migrationBuilder.DropTable(
                name: "launch_configs");

            migrationBuilder.DropTable(
                name: "launch_agents");
        }
    }
}
