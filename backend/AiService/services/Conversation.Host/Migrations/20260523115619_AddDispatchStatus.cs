using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conversation.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddDispatchStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssignedAgentUserId",
                table: "HumanServiceQueueEntries",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DispatchStatus",
                table: "HumanServiceQueueEntries",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "PendingDispatch");

            migrationBuilder.AddColumn<DateTime>(
                name: "DispatchedAtUtc",
                table: "HumanServiceQueueEntries",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AssignedAgentUserId",
                table: "HumanServiceQueueEntries");

            migrationBuilder.DropColumn(
                name: "DispatchStatus",
                table: "HumanServiceQueueEntries");

            migrationBuilder.DropColumn(
                name: "DispatchedAtUtc",
                table: "HumanServiceQueueEntries");
        }
    }
}
