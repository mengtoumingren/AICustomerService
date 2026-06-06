using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agents.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddAgentToolVariables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AgentToolVariables",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgentToolVariables", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgentToolVariables_AppId",
                table: "AgentToolVariables",
                column: "AppId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentToolVariables_AppId_Name",
                table: "AgentToolVariables",
                columns: new[] { "AppId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgentToolVariables");
        }
    }
}
