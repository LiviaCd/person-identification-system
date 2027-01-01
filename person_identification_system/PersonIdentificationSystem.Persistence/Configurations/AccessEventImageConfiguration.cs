using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class AccessEventImageConfiguration : IEntityTypeConfiguration<AccessEventImage>
{
    public void Configure(EntityTypeBuilder<AccessEventImage> builder)
    {
        builder.ToTable("AccessEventImages");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Jpeg).IsRequired().HasMaxLength(AccessEventImage.MaxBytes);
        builder.Property(i => i.AtUtc);
        builder.HasOne<AccessEvent>().WithOne().HasForeignKey<AccessEventImage>(i => i.Id).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(i => new { i.OrganizationId, i.AtUtc });
    }
}
