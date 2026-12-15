using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Persistence.Configurations;

public sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("Persons");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.FullName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.ExternalReference)
            .HasMaxLength(100);

        builder.Property(p => p.CreatedAtUtc)
            .IsRequired();

        builder.Property(p => p.Avatar)
            .HasMaxLength(32_000);

        builder.Navigation(p => p.FaceTemplates)
            .HasField("_faceTemplates")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.FaceTemplates)
            .WithOne()
            .HasForeignKey(f => f.PersonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
