using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Applications.Host.Migrations
{
    /// <inheritdoc />
    public partial class SplitServiceStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ServiceStatus",
                table: "ApplicationMembers",
                newName: "TicketServiceStatus");

            migrationBuilder.AddColumn<int>(
                name: "CustomerServiceStatus",
                table: "ApplicationMembers",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomerServiceStatus",
                table: "ApplicationMembers");

            migrationBuilder.RenameColumn(
                name: "TicketServiceStatus",
                table: "ApplicationMembers",
                newName: "ServiceStatus");
        }
    }
}
