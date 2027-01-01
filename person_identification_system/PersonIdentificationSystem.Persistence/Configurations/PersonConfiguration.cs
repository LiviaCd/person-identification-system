using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("Persons");

        builder.HasKey(p => p.Id);

        builder.HasIndex(p => new { p.OrganizationId, p.FullName });

        builder.Property(p => p.FullName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.ExternalReference)
            .HasMaxLength(100);

        builder.Property(p => p.Gender)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(p => p.CreatedAtUtc)
            .IsRequired();

        builder.Property(p => p.Avatar)
            .HasMaxLength(256_000);
    }
}
