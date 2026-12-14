using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CemacBourseCalc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NominalActionFacultatif : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_titre_nominal",
                table: "titre");

            migrationBuilder.AlterColumn<decimal>(
                name: "nominal",
                table: "titre",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "ck_titre_nominal",
                table: "titre",
                sql: "nominal IS NULL OR nominal > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_titre_nominal_obligation",
                table: "titre",
                sql: "type_titre <> 'Obligation' OR nominal IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_titre_nominal",
                table: "titre");

            migrationBuilder.DropCheckConstraint(
                name: "ck_titre_nominal_obligation",
                table: "titre");

            migrationBuilder.AlterColumn<decimal>(
                name: "nominal",
                table: "titre",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_titre_nominal",
                table: "titre",
                sql: "nominal > 0");
        }
    }
}
