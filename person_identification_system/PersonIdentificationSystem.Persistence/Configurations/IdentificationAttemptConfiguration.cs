using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Identification;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class IdentificationAttemptConfiguration : IEntityTypeConfiguration<IdentificationAttempt>
{
    public void Configure(EntityTypeBuilder<IdentificationAttempt> builder)
    {
        builder.ToTable("IdentificationAttempts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Outcome)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.AttemptedAtUtc)
            .IsRequired();

        builder.Property(a => a.Camera)
            .HasMaxLength(200);

        builder.Property(a => a.CameraId);

        builder.HasIndex(a => new { a.OrganizationId, a.AttemptedAtUtc });

        builder.HasIndex(a => new { a.MatchedPersonId, a.AttemptedAtUtc });
    }
}
