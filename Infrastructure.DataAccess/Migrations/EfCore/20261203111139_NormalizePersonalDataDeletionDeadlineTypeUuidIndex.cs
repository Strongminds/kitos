using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.DataAccess.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class NormalizePersonalDataDeletionDeadlineTypeUuidIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM pg_catalog.pg_indexes
                        WHERE schemaname = 'dbo'
                            AND tablename = 'PersonalDataDeletionDeadlineTypes'
                            AND indexname = 'UX_Option_Uuid'
                    ) THEN
                        ALTER INDEX dbo."UX_Option_Uuid" RENAME TO "UX_Option_Uuid_PersonalDataDeletionDeadlineTypes";
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The preceding migration also creates the table-specific name with the current generator.
        }
    }
}
