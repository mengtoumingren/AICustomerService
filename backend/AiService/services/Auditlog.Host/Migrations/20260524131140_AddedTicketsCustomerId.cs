using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Auditlog.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddedTicketsCustomerId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomerId",
                table: "AuditLogEntries",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_CustomerId",
                table: "AuditLogEntries",
                column: "CustomerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AuditLogEntries_CustomerId",
                table: "AuditLogEntries");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "AuditLogEntries");
        }
    }
}
