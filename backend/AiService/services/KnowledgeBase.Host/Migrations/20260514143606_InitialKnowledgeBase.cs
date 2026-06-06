using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KnowledgeBase.Host.Migrations
{
    /// <inheritdoc />
    public partial class InitialKnowledgeBase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KnowledgeCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    HierarchyCode = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ParentHierarchyCode = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    Remark = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IndexStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IndexErrorMessage = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KnowledgeEntries_KnowledgeCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "KnowledgeCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeEntryTags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    KnowledgeEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    AppId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Value = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NormalizedValue = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeEntryTags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KnowledgeEntryTags_KnowledgeEntries_KnowledgeEntryId",
                        column: x => x.KnowledgeEntryId,
                        principalTable: "KnowledgeEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeCategories_AppId_Code",
                table: "KnowledgeCategories",
                columns: new[] { "AppId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeCategories_AppId_HierarchyCode",
                table: "KnowledgeCategories",
                columns: new[] { "AppId", "HierarchyCode" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeEntries_AppId_CategoryCode",
                table: "KnowledgeEntries",
                columns: new[] { "AppId", "CategoryCode" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeEntries_AppId_IndexStatus",
                table: "KnowledgeEntries",
                columns: new[] { "AppId", "IndexStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeEntries_CategoryId",
                table: "KnowledgeEntries",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeEntryTags_AppId_NormalizedValue",
                table: "KnowledgeEntryTags",
                columns: new[] { "AppId", "NormalizedValue" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeEntryTags_KnowledgeEntryId_NormalizedValue",
                table: "KnowledgeEntryTags",
                columns: new[] { "KnowledgeEntryId", "NormalizedValue" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KnowledgeEntryTags");

            migrationBuilder.DropTable(
                name: "KnowledgeEntries");

            migrationBuilder.DropTable(
                name: "KnowledgeCategories");
        }
    }
}
