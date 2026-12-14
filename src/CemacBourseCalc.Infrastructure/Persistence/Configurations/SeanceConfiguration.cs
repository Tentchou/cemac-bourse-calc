using CemacBourseCalc.Domain.Place;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CemacBourseCalc.Infrastructure.Persistence.Configurations;

/// <summary>Une ligne par séance (environ 250 par an) : la clé est la date, aucun autre index n'est utile.</summary>
public sealed class SeanceConfiguration : IEntityTypeConfiguration<Seance>
{
    public void Configure(EntityTypeBuilder<Seance> b)
    {
        b.ToTable("seance", t =>
        {
            t.HasCheckConstraint("ck_seance_numero", "numero_bulletin > 0");
            t.HasCheckConstraint("ck_seance_indice", "indice IS NULL OR indice > 0");
            t.HasCheckConstraint("ck_seance_variation", "variation_indice IS NULL OR variation_indice > -100");
            t.HasCheckConstraint("ck_seance_transactions", "nombre_transactions IS NULL OR nombre_transactions >= 0");
            t.HasCheckConstraint("ck_seance_valeurs", "(valeur_actions IS NULL OR valeur_actions >= 0) AND (valeur_obligations IS NULL OR valeur_obligations >= 0)");
        });
        b.HasKey(s => s.DateSeance);
        b.Property(s => s.Indice).HasPrecision(12, 2);
        b.Property(s => s.VariationIndice).HasPrecision(7, 2);
        b.Property(s => s.ValeurActions).HasPrecision(18, 2);
        b.Property(s => s.ValeurObligations).HasPrecision(18, 2);
    }
}
