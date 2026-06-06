using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agents.Host.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAgentToolVariableAddisConfidential : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsConfidential",
                table: "AgentToolVariables",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsConfidential",
                table: "AgentToolVariables");
        }
    }
}
