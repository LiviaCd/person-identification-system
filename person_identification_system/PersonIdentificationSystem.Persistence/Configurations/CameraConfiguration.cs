using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class CameraConfiguration : IEntityTypeConfiguration<Camera>
{
    public void Configure(EntityTypeBuilder<Camera> builder)
    {
        builder.ToTable("Cameras");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.Address).HasMaxLength(500).IsRequired();
        builder.Property(c => c.Location).HasMaxLength(200);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.LastError).HasMaxLength(300);

        builder.Property(c => c.Latitude);
        builder.Property(c => c.Longitude);

        builder.Property(c => c.Direction).HasConversion<string>().HasMaxLength(10);
        builder.HasOne<Zone>().WithMany().HasForeignKey(c => c.ZoneId).OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(c => c.Label);
        builder.Ignore(c => c.HasCredentials);

        builder.HasIndex(c => new { c.OrganizationId, c.Name }).IsUnique();
    }
}
