using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Conversation.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerOnlineStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCustomerOnline",
                table: "ConversationSessions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastOfflineAtUtc",
                table: "ConversationSessions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastOnlineAtUtc",
                table: "ConversationSessions",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsCustomerOnline",
                table: "ConversationSessions");

            migrationBuilder.DropColumn(
                name: "LastOfflineAtUtc",
                table: "ConversationSessions");

            migrationBuilder.DropColumn(
                name: "LastOnlineAtUtc",
                table: "ConversationSessions");
        }
    }
}
