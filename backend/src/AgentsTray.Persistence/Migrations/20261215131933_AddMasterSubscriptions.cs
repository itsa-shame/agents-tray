using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentsTray.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMasterSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }
    }
}
