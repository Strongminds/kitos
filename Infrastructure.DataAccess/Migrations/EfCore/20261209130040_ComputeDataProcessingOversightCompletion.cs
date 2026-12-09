using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.DataAccess.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class ComputeDataProcessingOversightCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsOversightCompleted",
                schema: "dbo",
                table: "DataProcessingRegistrations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IsOversightCompleted",
                schema: "dbo",
                table: "DataProcessingRegistrations",
                type: "integer",
                nullable: true);
        }
    }
}
