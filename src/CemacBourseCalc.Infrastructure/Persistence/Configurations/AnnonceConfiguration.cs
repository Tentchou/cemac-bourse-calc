using CemacBourseCalc.Domain.Administration;
using CemacBourseCalc.Domain.Annonces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CemacBourseCalc.Infrastructure.Persistence.Configurations;

public sealed class AnnonceConfiguration : IEntityTypeConfiguration<Annonce>
{
    public void Configure(EntityTypeBuilder<Annonce> b)
    {
        b.ToTable("annonce", t =>
        {
            t.HasCheckConstraint("ck_annonce_categorie", Contraintes.ValeursEnum<CategorieAnnonce>("categorie"));
            t.HasCheckConstraint("ck_annonce_statut", Contraintes.ValeursEnum<StatutAnnonce>("statut"));
            t.HasCheckConstraint("ck_annonce_publiee_le", $"statut <> '{nameof(StatutAnnonce.Publiee)}' OR publiee_le IS NOT NULL");
        });
        b.HasKey(a => a.Id);
        b.Property(a => a.Id).ValueGeneratedNever();
        b.Property(a => a.Categorie).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.Statut).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.Titre).HasMaxLength(Annonce.TitreMaximum).IsRequired();
        b.Property(a => a.Texte).HasMaxLength(Annonce.TexteMaximum).IsRequired();
        b.Property(a => a.TitreEn).HasMaxLength(Annonce.TitreMaximum);
        b.Property(a => a.TexteEn).HasMaxLength(Annonce.TexteMaximum);
        b.Property(a => a.Source).HasMaxLength(Annonce.SourceMaximum).IsRequired();
        b.Property(a => a.LienSource).HasMaxLength(Annonce.LienMaximum);
        b.Property(a => a.ALaUne).HasColumnName("a_la_une");

        b.HasOne<Administrateur>().WithMany().HasForeignKey(a => a.ModifieeParId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(a => a.Image).WithOne().HasForeignKey<ImageAnnonce>(i => i.AnnonceId).OnDelete(DeleteBehavior.Cascade);

        // La page publique : les dernières annonces publiées.
        b.HasIndex(a => a.PublieeLe).HasFilter($"statut = '{nameof(StatutAnnonce.Publiee)}'");
    }
}
