using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agents.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddModelProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AgentCallRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    MonthlyCallCount = table.Column<int>(type: "integer", nullable: false),
                    TotalCallCount = table.Column<int>(type: "integer", nullable: false),
                    LimitCount = table.Column<int>(type: "integer", nullable: false),
                    RecordMonth = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgentCallRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ModelProviders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProviderName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ProviderCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProviderType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ConfigContent = table.Column<string>(type: "text", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModelProviders", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgentCallRecords_AppId",
                table: "AgentCallRecords",
                column: "AppId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ModelProviders_AppId",
                table: "ModelProviders",
                column: "AppId");

            migrationBuilder.CreateIndex(
                name: "IX_ModelProviders_AppId_ProviderCode",
                table: "ModelProviders",
                columns: new[] { "AppId", "ProviderCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgentCallRecords");

            migrationBuilder.DropTable(
                name: "ModelProviders");
        }
    }
}
