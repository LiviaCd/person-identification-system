using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class AccessGrantConfiguration : IEntityTypeConfiguration<AccessGrant>
{
    public void Configure(EntityTypeBuilder<AccessGrant> builder)
    {
        builder.ToTable("AccessGrants");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Days);
        builder.Property(g => g.FromTime);
        builder.Property(g => g.ToTime);
        builder.Property(g => g.ValidFrom);
        builder.Property(g => g.ValidUntil);

        // Access goes with its person or its zone.
        builder.HasOne<Person>().WithMany().HasForeignKey(g => g.PersonId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Zone>().WithMany().HasForeignKey(g => g.ZoneId).OnDelete(DeleteBehavior.Cascade);
    }
}
