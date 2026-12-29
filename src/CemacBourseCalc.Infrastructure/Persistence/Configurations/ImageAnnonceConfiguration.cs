using CemacBourseCalc.Domain.Annonces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CemacBourseCalc.Infrastructure.Persistence.Configurations;

public sealed class ImageAnnonceConfiguration : IEntityTypeConfiguration<ImageAnnonce>
{
    public void Configure(EntityTypeBuilder<ImageAnnonce> b)
    {
        b.ToTable("annonce_image", t => t.HasCheckConstraint("ck_annonce_image_taille", $"octet_length(contenu) <= {ImageAnnonce.TailleMaximum}"));
        b.HasKey(i => i.Id);
        b.Property(i => i.Id).ValueGeneratedNever();
        b.Property(i => i.TypeMime).HasMaxLength(20).IsRequired();
        b.Property(i => i.Legende).HasMaxLength(ImageAnnonce.LegendeMaximum);
        b.Property(i => i.Contenu).IsRequired();

        b.HasIndex(i => new { i.AnnonceId, i.Ordre });
    }
}
