using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CemacBourseCalc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyntheseSeance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "seance",
                columns: table => new
                {
                    date_seance = table.Column<DateOnly>(type: "date", nullable: false),
                    numero_bulletin = table.Column<int>(type: "integer", nullable: false),
                    indice = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    variation_indice = table.Column<decimal>(type: "numeric(7,2)", precision: 7, scale: 2, nullable: true),
                    nombre_transactions = table.Column<int>(type: "integer", nullable: true),
                    valeur_actions = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    valeur_obligations = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_seance", x => x.date_seance);
                    table.CheckConstraint("ck_seance_indice", "indice IS NULL OR indice > 0");
                    table.CheckConstraint("ck_seance_numero", "numero_bulletin > 0");
                    table.CheckConstraint("ck_seance_transactions", "nombre_transactions IS NULL OR nombre_transactions >= 0");
                    table.CheckConstraint("ck_seance_valeurs", "(valeur_actions IS NULL OR valeur_actions >= 0) AND (valeur_obligations IS NULL OR valeur_obligations >= 0)");
                    table.CheckConstraint("ck_seance_variation", "variation_indice IS NULL OR variation_indice > -100");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "seance");
        }
    }
}
