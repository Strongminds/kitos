using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.DataAccess.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class ClearArchiveSystemUuidOnSystemDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Snapshot_ItSystem_ItSystemUuid",
                schema: "dbo",
                table: "Snapshot");

            migrationBuilder.AlterColumn<Guid>(
                name: "ItSystemUuid",
                schema: "dbo",
                table: "Snapshot",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddForeignKey(
                name: "FK_Snapshot_ItSystem_ItSystemUuid",
                schema: "dbo",
                table: "Snapshot",
                column: "ItSystemUuid",
                principalSchema: "dbo",
                principalTable: "ItSystem",
                principalColumn: "Uuid",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                LOCK TABLE dbo."Snapshot" IN ACCESS EXCLUSIVE MODE;
                DO $guard$
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo."Snapshot" WHERE "ItSystemUuid" IS NULL) THEN
                        RAISE EXCEPTION 'Cannot downgrade while detached system usage archives exist. Restore their system references before retrying.';
                    END IF;
                END $guard$;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Snapshot_ItSystem_ItSystemUuid",
                schema: "dbo",
                table: "Snapshot");

            migrationBuilder.AlterColumn<Guid>(
                name: "ItSystemUuid",
                schema: "dbo",
                table: "Snapshot",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Snapshot_ItSystem_ItSystemUuid",
                schema: "dbo",
                table: "Snapshot",
                column: "ItSystemUuid",
                principalSchema: "dbo",
                principalTable: "ItSystem",
                principalColumn: "Uuid",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
