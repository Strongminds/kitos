using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.DataAccess.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class AllowMultipleSystemUsageDataClassifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DataClassificationNamesAsCsv",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ItSystemUsageDataClassifications",
                schema: "dbo",
                columns: table => new
                {
                    ItSystemCategoryId = table.Column<int>(type: "integer", nullable: false),
                    ItSystemUsageId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItSystemUsageDataClassifications", x => new { x.ItSystemCategoryId, x.ItSystemUsageId });
                    table.ForeignKey(
                        name: "FK_ItSystemUsageDataClassifications_ItSystemCategories_ItSyste~",
                        column: x => x.ItSystemCategoryId,
                        principalSchema: "dbo",
                        principalTable: "ItSystemCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ItSystemUsageDataClassifications_ItSystemUsage_ItSystemUsag~",
                        column: x => x.ItSystemUsageId,
                        principalSchema: "dbo",
                        principalTable: "ItSystemUsage",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ItSystemUsageDataClassifications_ItSystemUsageId",
                schema: "dbo",
                table: "ItSystemUsageDataClassifications",
                column: "ItSystemUsageId");

            migrationBuilder.Sql("""
                INSERT INTO dbo."ItSystemUsageDataClassifications" ("ItSystemCategoryId", "ItSystemUsageId")
                SELECT "ItSystemCategoriesId", "Id"
                FROM dbo."ItSystemUsage"
                WHERE "ItSystemCategoriesId" IS NOT NULL;

                UPDATE dbo."ItSystemUsageOverviewReadModels" AS overview
                SET "DataClassificationNamesAsCsv" = COALESCE(classification."Name", '')
                FROM dbo."ItSystemUsage" AS usage
                LEFT JOIN dbo."ItSystemCategories" AS classification ON classification."Id" = usage."ItSystemCategoriesId"
                WHERE overview."SourceEntityId" = usage."Id";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_ItSystemUsage_ItSystemCategories_ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsage");

            migrationBuilder.DropIndex(
                name: "IX_ItSystemUsage_ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsage");

            migrationBuilder.DropColumn(
                name: "ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsage");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM dbo."ItSystemUsageDataClassifications"
                        GROUP BY "ItSystemUsageId"
                        HAVING COUNT(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Cannot revert data classifications while any system usage has multiple selections.';
                    END IF;
                END;
                $$;
                """);

            migrationBuilder.AddColumn<int>(
                name: "ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsage",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItSystemUsage_ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsage",
                column: "ItSystemCategoriesId");

            migrationBuilder.AddForeignKey(
                name: "FK_ItSystemUsage_ItSystemCategories_ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsage",
                column: "ItSystemCategoriesId",
                principalSchema: "dbo",
                principalTable: "ItSystemCategories",
                principalColumn: "Id");

            migrationBuilder.Sql("""
                UPDATE dbo."ItSystemUsage" AS usage
                SET "ItSystemCategoriesId" = selection."ItSystemCategoryId"
                FROM dbo."ItSystemUsageDataClassifications" AS selection
                WHERE usage."Id" = selection."ItSystemUsageId";
                """);

            migrationBuilder.DropTable(
                name: "ItSystemUsageDataClassifications",
                schema: "dbo");

            migrationBuilder.DropColumn(
                name: "DataClassificationNamesAsCsv",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");
        }
    }
}
