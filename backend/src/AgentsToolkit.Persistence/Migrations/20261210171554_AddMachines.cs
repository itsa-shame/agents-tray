using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsToolkit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMachines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "machines",
                columns: table => new
                {
                    machine_id = table.Column<string>(type: "TEXT", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    address = table.Column<string>(type: "TEXT", nullable: false),
                    port = table.Column<int>(type: "INTEGER", nullable: false),
                    user = table.Column<string>(type: "TEXT", nullable: false),
                    identity_file = table.Column<string>(type: "TEXT", nullable: true),
                    known_build = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_machines", x => x.machine_id);
                });

            migrationBuilder.CreateTable(
                name: "folder_mappings",
                columns: table => new
                {
                    machine_id = table.Column<string>(type: "TEXT", nullable: false),
                    local_folder = table.Column<string>(type: "TEXT", nullable: false),
                    server_folder = table.Column<string>(type: "TEXT", nullable: false),
                    ignores = table.Column<string>(type: "TEXT", nullable: false),
                    line_endings = table.Column<string>(type: "TEXT", nullable: false),
                    exchanged_refs = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_folder_mappings", x => new { x.machine_id, x.local_folder });
                    table.ForeignKey(
                        name: "fk_folder_mappings_machines_machine_id",
                        column: x => x.machine_id,
                        principalTable: "machines",
                        principalColumn: "machine_id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "folder_mappings");

            migrationBuilder.DropTable(
                name: "machines");
        }
    }
}
