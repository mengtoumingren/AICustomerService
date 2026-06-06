using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Auditlog.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddedAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditLogEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    OperatorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    OperatorSource = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TargetUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResourceType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ResourceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ServiceName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ActionType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Result = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ActionTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Remarks = table.Column<string>(type: "text", nullable: true),
                    Detail = table.Column<string>(type: "text", nullable: true),
                    ClientIp = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CorrelationId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    AppId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DurationMs = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OperatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_AccountId",
                table: "AuditLogEntries",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_AccountId_ActionTime",
                table: "AuditLogEntries",
                columns: new[] { "AccountId", "ActionTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_ActionTime",
                table: "AuditLogEntries",
                column: "ActionTime");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_ActionType",
                table: "AuditLogEntries",
                column: "ActionType");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_AppId",
                table: "AuditLogEntries",
                column: "AppId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_CreatedAt",
                table: "AuditLogEntries",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_Result",
                table: "AuditLogEntries",
                column: "Result");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_Result_ActionTime",
                table: "AuditLogEntries",
                columns: new[] { "Result", "ActionTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_ServiceName",
                table: "AuditLogEntries",
                column: "ServiceName");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_ServiceName_ActionType_ActionTime",
                table: "AuditLogEntries",
                columns: new[] { "ServiceName", "ActionType", "ActionTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_TargetUserId",
                table: "AuditLogEntries",
                column: "TargetUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_TenantId",
                table: "AuditLogEntries",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogEntries_TenantId_ActionTime",
                table: "AuditLogEntries",
                columns: new[] { "TenantId", "ActionTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogEntries");
        }
    }
}
