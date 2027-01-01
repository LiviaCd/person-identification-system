using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class AccessEventConfiguration : IEntityTypeConfiguration<AccessEvent>
{
    public void Configure(EntityTypeBuilder<AccessEvent> builder)
    {
        builder.ToTable("AccessEvents");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.CameraId);
        builder.Property(e => e.Camera).HasMaxLength(100).IsRequired();
        builder.Property(e => e.ZoneId);
        builder.Property(e => e.Zone).HasMaxLength(320).IsRequired();
        builder.Property(e => e.Direction).HasConversion<string>().HasMaxLength(10);
        builder.Property(e => e.PersonId);
        builder.Property(e => e.Confidence);
        builder.Property(e => e.AtUtc);
        builder.Property(e => e.Decision).HasConversion<string>().HasMaxLength(10);
        builder.Property(e => e.Reason).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(e => new { e.OrganizationId, e.AtUtc });
    }
}
