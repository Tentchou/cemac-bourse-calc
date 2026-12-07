using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CemacBourseCalc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ParametresFraisBourse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "parametre",
                columns: new[] { "cle", "libelle", "modifie_le", "modifie_par_id", "valeur" },
                values: new object[,]
                {
                    { "PART_RETROCESSION_COSUMAF", "Rétrocession COSUMAF, en % de la commission BVMAC (comprise dedans)", null, null, "10" },
                    { "TAUX_COMMISSION_BR_VENTE", "Commission de la banque de règlement à la vente, en % du montant brut (taux non publié)", null, null, "0" },
                    { "TAUX_COMMISSION_BVMAC", "Commission de courtage BVMAC, en % du montant brut (grille BVMAC)", null, null, "0.30" },
                    { "TAUX_COMMISSION_SDB", "Commission de la société de bourse proposée par défaut, en % du montant brut", null, null, "0.30" },
                    { "TAUX_COMMISSION_SDB_MAXIMUM", "Plafond de la commission de la société de bourse (COSUMAF 2024), en % du montant brut", null, null, "0.50" },
                    { "TAUX_TVA_COMMISSION_SDB", "TVA sur la commission de la société de bourse proposée par défaut, en %", null, null, "19.25" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "parametre",
                keyColumn: "cle",
                keyValue: "PART_RETROCESSION_COSUMAF");

            migrationBuilder.DeleteData(
                table: "parametre",
                keyColumn: "cle",
                keyValue: "TAUX_COMMISSION_BR_VENTE");

            migrationBuilder.DeleteData(
                table: "parametre",
                keyColumn: "cle",
                keyValue: "TAUX_COMMISSION_BVMAC");

            migrationBuilder.DeleteData(
                table: "parametre",
                keyColumn: "cle",
                keyValue: "TAUX_COMMISSION_SDB");

            migrationBuilder.DeleteData(
                table: "parametre",
                keyColumn: "cle",
                keyValue: "TAUX_COMMISSION_SDB_MAXIMUM");

            migrationBuilder.DeleteData(
                table: "parametre",
                keyColumn: "cle",
                keyValue: "TAUX_TVA_COMMISSION_SDB");
        }
    }
}
