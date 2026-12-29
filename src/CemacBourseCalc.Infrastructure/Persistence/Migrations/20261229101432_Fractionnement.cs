using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CemacBourseCalc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Fractionnement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "fractionnement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    titre_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facteur = table.Column<int>(type: "integer", nullable: false),
                    date_effet = table.Column<DateOnly>(type: "date", nullable: false),
                    lien_avis = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    applique_le = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fractionnement", x => x.id);
                    table.CheckConstraint("ck_fractionnement_applique_le", "applique_le IS NULL OR applique_le >= date_effet");
                    table.CheckConstraint("ck_fractionnement_facteur", "facteur BETWEEN 2 AND 1000");
                    table.ForeignKey(
                        name: "fk_fractionnement_action_titre_id",
                        column: x => x.titre_id,
                        principalTable: "action",
                        principalColumn: "titre_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_fractionnement_titre_id_date_effet",
                table: "fractionnement",
                columns: new[] { "titre_id", "date_effet" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fractionnement");
        }
    }
}
