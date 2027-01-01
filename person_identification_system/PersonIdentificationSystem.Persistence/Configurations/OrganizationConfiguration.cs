using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Name).HasMaxLength(Organization.MaxName).IsRequired();
        builder.HasIndex(o => o.Name).IsUnique();
        builder.Property(o => o.Mode).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.IsActive);
        builder.Property(o => o.CreatedAtUtc);
        builder.Property(o => o.TimeZoneId).HasMaxLength(64).IsRequired().HasDefaultValue(Organization.DefaultTimeZoneId);
        builder.Property(o => o.UnknownImageDays).HasDefaultValue(Organization.DefaultUnknownImageDays);
    }
}
