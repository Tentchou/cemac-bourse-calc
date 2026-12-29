using CemacBourseCalc.Domain.Annonces;
using CemacBourseCalc.Domain.Titres;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ActionCotee = CemacBourseCalc.Domain.Titres.Action;

namespace CemacBourseCalc.Infrastructure.Persistence.Configurations;

public sealed class FractionnementConfiguration : IEntityTypeConfiguration<Fractionnement>
{
    public void Configure(EntityTypeBuilder<Fractionnement> b)
    {
        b.ToTable("fractionnement", t =>
        {
            t.HasCheckConstraint("ck_fractionnement_facteur", $"facteur BETWEEN {Fractionnement.FacteurMinimum} AND {Fractionnement.FacteurMaximum}");
            t.HasCheckConstraint("ck_fractionnement_applique_le", "applique_le IS NULL OR applique_le >= date_effet");
        });
        b.HasKey(f => f.Id);
        b.Property(f => f.Id).ValueGeneratedNever();
        b.Property(f => f.LienAvis).HasMaxLength(Annonce.LienMaximum);

        b.HasOne<ActionCotee>().WithMany().HasForeignKey(f => f.TitreId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(f => new { f.TitreId, f.DateEffet }).IsUnique();
    }
}
