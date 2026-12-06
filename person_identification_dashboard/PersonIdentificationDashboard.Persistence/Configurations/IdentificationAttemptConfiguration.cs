using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationDashboard.Domain.Identification;

namespace PersonIdentificationDashboard.Persistence.Configurations;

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

        builder.HasIndex(a => a.AttemptedAtUtc);
    }
}
