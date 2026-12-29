using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CemacBourseCalc.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AnnoncesSuiteEtImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_annonce_image_annonce_id",
                table: "annonce_image");

            migrationBuilder.AddColumn<string>(
                name: "legende",
                table: "annonce_image",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ordre",
                table: "annonce_image",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "corps",
                table: "annonce",
                type: "character varying(12000)",
                maxLength: 12000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "corps_en",
                table: "annonce",
                type: "character varying(12000)",
                maxLength: 12000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "titre_id",
                table: "annonce",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_annonce_image_annonce_id_ordre",
                table: "annonce_image",
                columns: new[] { "annonce_id", "ordre" });

            migrationBuilder.CreateIndex(
                name: "ix_annonce_titre_id",
                table: "annonce",
                column: "titre_id");

            migrationBuilder.AddForeignKey(
                name: "fk_annonce_titres_titre_id",
                table: "annonce",
                column: "titre_id",
                principalTable: "titre",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_annonce_titres_titre_id",
                table: "annonce");

            migrationBuilder.DropIndex(
                name: "ix_annonce_image_annonce_id_ordre",
                table: "annonce_image");

            migrationBuilder.DropIndex(
                name: "ix_annonce_titre_id",
                table: "annonce");

            migrationBuilder.DropColumn(
                name: "legende",
                table: "annonce_image");

            migrationBuilder.DropColumn(
                name: "ordre",
                table: "annonce_image");

            migrationBuilder.DropColumn(
                name: "corps",
                table: "annonce");

            migrationBuilder.DropColumn(
                name: "corps_en",
                table: "annonce");

            migrationBuilder.DropColumn(
                name: "titre_id",
                table: "annonce");

            migrationBuilder.CreateIndex(
                name: "ix_annonce_image_annonce_id",
                table: "annonce_image",
                column: "annonce_id",
                unique: true);
        }
    }
}
