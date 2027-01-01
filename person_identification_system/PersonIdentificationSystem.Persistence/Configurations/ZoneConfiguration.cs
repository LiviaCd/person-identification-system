using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.ToTable("Zones");
        builder.HasKey(z => z.Id);
        builder.Property(z => z.Name).HasMaxLength(Zone.MaxName).IsRequired();
        builder.Property(z => z.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<Zone>().WithMany().HasForeignKey(z => z.ParentZoneId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(z => new { z.OrganizationId, z.Name });
    }
}
