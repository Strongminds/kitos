using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.DataAccess.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class AddRelatedInterfaceFieldsToItSystemUsageOverview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DependsOnInterfacesIdsAsCsv",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DependsOnInterfacesVersionsAsCsv",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DependsOnInterfacesIdsAsCsv",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "DependsOnInterfacesVersionsAsCsv",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");
        }
    }
}
