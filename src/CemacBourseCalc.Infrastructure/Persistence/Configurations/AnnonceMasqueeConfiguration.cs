using CemacBourseCalc.Domain.Administration;
using CemacBourseCalc.Domain.Annonces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CemacBourseCalc.Infrastructure.Persistence.Configurations;

public sealed class AnnonceMasqueeConfiguration : IEntityTypeConfiguration<AnnonceMasquee>
{
    public void Configure(EntityTypeBuilder<AnnonceMasquee> b)
    {
        b.ToTable("annonce_masquee");
        b.HasKey(m => m.Cle);
        b.Property(m => m.Cle).HasMaxLength(AnnonceMasquee.CleMaximum);
        b.HasOne<Administrateur>().WithMany().HasForeignKey(m => m.MasqueeParId).OnDelete(DeleteBehavior.Restrict);
    }
}
