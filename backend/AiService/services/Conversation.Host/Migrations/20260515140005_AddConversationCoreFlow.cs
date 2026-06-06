using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Conversation.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddConversationCoreFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiAssistantMessages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ConversationSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RoleId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    MessageContent = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiAssistantMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConversationMessages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ConversationSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SenderType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SenderId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    MessageContent = table.Column<string>(type: "text", nullable: false),
                    SentAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RelatedServiceRecordId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConversationReadStates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ConversationSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    UserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LatestReadMessageId = table.Column<long>(type: "bigint", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationReadStates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConversationServiceRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ConversationSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AgentUserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EndType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationServiceRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConversationSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CustomerId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastConversationAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastServedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LatestServiceRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessState = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AgentUserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HumanServiceQueueEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ConversationSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HumanServiceQueueEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiAssistantMessages_ConversationSessionId_Id",
                table: "AiAssistantMessages",
                columns: new[] { "ConversationSessionId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationMessages_AppId_CustomerId_SentAtUtc",
                table: "ConversationMessages",
                columns: new[] { "AppId", "CustomerId", "SentAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationMessages_ConversationSessionId_Id",
                table: "ConversationMessages",
                columns: new[] { "ConversationSessionId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationReadStates_ConversationSessionId_UserType_UserId",
                table: "ConversationReadStates",
                columns: new[] { "ConversationSessionId", "UserType", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConversationServiceRecords_AppId_AgentUserId_StartedAtUtc",
                table: "ConversationServiceRecords",
                columns: new[] { "AppId", "AgentUserId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationServiceRecords_ConversationSessionId_StartedAtU~",
                table: "ConversationServiceRecords",
                columns: new[] { "ConversationSessionId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationSessions_AppId_CustomerId",
                table: "ConversationSessions",
                columns: new[] { "AppId", "CustomerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConversationSessions_AppId_Status_AccessState",
                table: "ConversationSessions",
                columns: new[] { "AppId", "Status", "AccessState" });

            migrationBuilder.CreateIndex(
                name: "IX_HumanServiceQueueEntries_AppId_RequestedAtUtc",
                table: "HumanServiceQueueEntries",
                columns: new[] { "AppId", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_HumanServiceQueueEntries_ConversationSessionId",
                table: "HumanServiceQueueEntries",
                column: "ConversationSessionId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiAssistantMessages");

            migrationBuilder.DropTable(
                name: "ConversationMessages");

            migrationBuilder.DropTable(
                name: "ConversationReadStates");

            migrationBuilder.DropTable(
                name: "ConversationServiceRecords");

            migrationBuilder.DropTable(
                name: "ConversationSessions");

            migrationBuilder.DropTable(
                name: "HumanServiceQueueEntries");
        }
    }
}
