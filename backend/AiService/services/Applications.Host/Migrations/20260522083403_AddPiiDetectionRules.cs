using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Applications.Host.Migrations
{
    /// <inheritdoc />
    public partial class AddPiiDetectionRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PiiDetectionRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SensitiveType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DetectionMethod = table.Column<int>(type: "integer", nullable: false),
                    DetectionContent = table.Column<string>(type: "text", nullable: false),
                    ProcessingMethod = table.Column<int>(type: "integer", nullable: false),
                    ReplacementText = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PiiDetectionRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PiiDetectionRules_Applications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PiiDetectionRules_ApplicationId_Name",
                table: "PiiDetectionRules",
                columns: new[] { "ApplicationId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PiiDetectionRules");
        }
    }
}
