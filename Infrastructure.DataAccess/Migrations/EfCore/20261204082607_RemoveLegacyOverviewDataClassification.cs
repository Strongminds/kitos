using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.DataAccess.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class RemoveLegacyOverviewDataClassification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ItSystemUsageOverviewReadModel_Index_ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropIndex(
                name: "ItSystemUsageOverviewReadModel_Index_ItSystemCategoriesName",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropIndex(
                name: "ItSystemUsageOverviewReadModel_Index_ItSystemCategoriesUuid",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "ItSystemCategoriesName",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "ItSystemCategoriesUuid",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ItSystemCategoriesName",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ItSystemCategoriesUuid",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE dbo."ItSystemUsageOverviewReadModels" AS overview
                SET "ItSystemCategoriesId" = category."Id",
                    "ItSystemCategoriesName" = category."Name",
                    "ItSystemCategoriesUuid" = category."Uuid"
                FROM (
                    SELECT DISTINCT ON ("ItSystemUsageId") "ItSystemUsageId", "ItSystemCategoryId"
                    FROM dbo."ItSystemUsageDataClassifications"
                    ORDER BY "ItSystemUsageId", "ItSystemCategoryId"
                ) AS first_selection
                JOIN dbo."ItSystemCategories" AS category ON category."Id" = first_selection."ItSystemCategoryId"
                WHERE overview."SourceEntityId" = first_selection."ItSystemUsageId";
                """);

            migrationBuilder.CreateIndex(
                name: "ItSystemUsageOverviewReadModel_Index_ItSystemCategoriesId",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                column: "ItSystemCategoriesId");

            migrationBuilder.CreateIndex(
                name: "ItSystemUsageOverviewReadModel_Index_ItSystemCategoriesName",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                column: "ItSystemCategoriesName");

            migrationBuilder.CreateIndex(
                name: "ItSystemUsageOverviewReadModel_Index_ItSystemCategoriesUuid",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                column: "ItSystemCategoriesUuid");
        }
    }
}
