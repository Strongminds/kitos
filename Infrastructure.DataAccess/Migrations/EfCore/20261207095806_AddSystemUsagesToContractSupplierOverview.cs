using System;
using Core.DomainModel.BackgroundJobs;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.DataAccess.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class AddSystemUsagesToContractSupplierOverview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HighestSystemCriticalityName",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HighestSystemCriticalityRank",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HighestSystemCriticalityUuid",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ItSystemUsagesCsv",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int[]>(
                name: "SourceContractIds",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels",
                type: "integer[]",
                nullable: false,
                defaultValueSql: "ARRAY[]::integer[]");

            migrationBuilder.CreateTable(
                name: "ItContractSupplierOverviewItSystemUsageReadModels",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ItSystemUsageId = table.Column<int>(type: "integer", nullable: false),
                    ItSystemUsageUuid = table.Column<Guid>(type: "uuid", nullable: false),
                    ItSystemUuid = table.Column<Guid>(type: "uuid", nullable: false),
                    ItSystemName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ParentId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItContractSupplierOverviewItSystemUsageReadModels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItContractSupplierOverviewItSystemUsageReadModels_ItContrac~",
                        column: x => x.ParentId,
                        principalSchema: "dbo",
                        principalTable: "ItContractSupplierOverviewReadModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ItContractSupplierOverviewReadModels_SourceContractIds",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels",
                column: "SourceContractIds")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_ItContractSupplierOverviewItSystemUsageReadModels_ParentId_~",
                schema: "dbo",
                table: "ItContractSupplierOverviewItSystemUsageReadModels",
                columns: new[] { "ParentId", "ItSystemUsageId" },
                unique: true);

            migrationBuilder.Sql($"""
                INSERT INTO dbo."PendingReadModelUpdates" ("SourceId", "CreatedAt", "Category")
                SELECT MIN("Id"), NOW() AT TIME ZONE 'UTC', {(int)PendingReadModelUpdateSourceCategory.ItContract_SupplierOverview}
                FROM dbo."ItContract"
                WHERE "SupplierId" IS NOT NULL
                GROUP BY "OrganizationId", "SupplierId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ItContractSupplierOverviewItSystemUsageReadModels",
                schema: "dbo");

            migrationBuilder.DropIndex(
                name: "IX_ItContractSupplierOverviewReadModels_SourceContractIds",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "HighestSystemCriticalityName",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "HighestSystemCriticalityRank",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "HighestSystemCriticalityUuid",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "ItSystemUsagesCsv",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels");

            migrationBuilder.DropColumn(
                name: "SourceContractIds",
                schema: "dbo",
                table: "ItContractSupplierOverviewReadModels");
        }
    }
}
