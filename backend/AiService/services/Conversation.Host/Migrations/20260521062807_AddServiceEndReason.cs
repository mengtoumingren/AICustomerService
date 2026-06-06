using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conversation.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceEndReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EndReasonContent",
                table: "ConversationServiceRecords",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EndReasonType",
                table: "ConversationServiceRecords",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndReasonContent",
                table: "ConversationServiceRecords");

            migrationBuilder.DropColumn(
                name: "EndReasonType",
                table: "ConversationServiceRecords");
        }
    }
}
