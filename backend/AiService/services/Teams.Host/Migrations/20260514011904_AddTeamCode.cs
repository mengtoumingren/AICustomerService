using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teams.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Teams",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_Code",
                table: "Teams",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Teams_Code",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Teams");
        }
    }
}
