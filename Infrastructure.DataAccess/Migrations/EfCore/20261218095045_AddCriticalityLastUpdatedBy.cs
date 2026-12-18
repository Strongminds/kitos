using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.DataAccess.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class AddCriticalityLastUpdatedBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CriticalityLastUpdatedBy",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsage",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ItSystemUsageOverviewReadModels_CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels",
                column: "CriticalityLastUpdatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ItSystemUsage_CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsage",
                column: "CriticalityLastUpdatedById");

            migrationBuilder.AddForeignKey(
                name: "FK_ItSystemUsage_User_CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsage",
                column: "CriticalityLastUpdatedById",
                principalSchema: "dbo",
                principalTable: "User",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ItSystemUsage_User_CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsage");

            migrationBuilder.DropIndex(
                name: "IX_ItSystemUsageOverviewReadModels_CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropIndex(
                name: "IX_ItSystemUsage_CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsage");

            migrationBuilder.DropColumn(
                name: "CriticalityLastUpdatedBy",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsageOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "CriticalityLastUpdatedById",
                schema: "dbo",
                table: "ItSystemUsage");
        }
    }
}
