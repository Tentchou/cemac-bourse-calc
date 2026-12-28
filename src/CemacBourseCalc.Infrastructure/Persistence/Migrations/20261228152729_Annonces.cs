using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CemacBourseCalc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Annonces : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "annonce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    categorie = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    titre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    texte = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    titre_en = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    texte_en = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    source = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    lien_source = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    a_la_une = table.Column<bool>(type: "boolean", nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    publiee_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modifiee_par_id = table.Column<Guid>(type: "uuid", nullable: false),
                    modifiee_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_annonce", x => x.id);
                    table.CheckConstraint("ck_annonce_categorie", "categorie IN ('Marche', 'Paiement', 'Societe', 'Institution', 'Info')");
                    table.CheckConstraint("ck_annonce_publiee_le", "statut <> 'Publiee' OR publiee_le IS NOT NULL");
                    table.CheckConstraint("ck_annonce_statut", "statut IN ('Brouillon', 'Publiee')");
                    table.ForeignKey(
                        name: "fk_annonce_administrateur_modifiee_par_id",
                        column: x => x.modifiee_par_id,
                        principalTable: "administrateur",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "annonce_masquee",
                columns: table => new
                {
                    cle = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    masquee_par_id = table.Column<Guid>(type: "uuid", nullable: false),
                    masquee_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_annonce_masquee", x => x.cle);
                    table.ForeignKey(
                        name: "fk_annonce_masquee_administrateur_masquee_par_id",
                        column: x => x.masquee_par_id,
                        principalTable: "administrateur",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "annonce_image",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    annonce_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_mime = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    contenu = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_annonce_image", x => x.id);
                    table.CheckConstraint("ck_annonce_image_taille", "octet_length(contenu) <= 1000000");
                    table.ForeignKey(
                        name: "fk_annonce_image_annonce_annonce_id",
                        column: x => x.annonce_id,
                        principalTable: "annonce",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_annonce_modifiee_par_id",
                table: "annonce",
                column: "modifiee_par_id");

            migrationBuilder.CreateIndex(
                name: "ix_annonce_publiee_le",
                table: "annonce",
                column: "publiee_le",
                filter: "statut = 'Publiee'");

            migrationBuilder.CreateIndex(
                name: "ix_annonce_image_annonce_id",
                table: "annonce_image",
                column: "annonce_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_annonce_masquee_masquee_par_id",
                table: "annonce_masquee",
                column: "masquee_par_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "annonce_image");

            migrationBuilder.DropTable(
                name: "annonce_masquee");

            migrationBuilder.DropTable(
                name: "annonce");
        }
    }
}
