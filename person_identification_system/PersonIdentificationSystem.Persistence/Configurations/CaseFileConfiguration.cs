using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Persistence.Configurations;

public sealed class CaseFileConfiguration : IEntityTypeConfiguration<CaseFile>
{
    public void Configure(EntityTypeBuilder<CaseFile> builder)
    {
        builder.ToTable("CaseFiles");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.OrganizationId);

        // The properties are set only at creation, so they are listed for EF to map them.
        builder.Property(c => c.Type);
        builder.Property(c => c.Institution).HasMaxLength(200).IsRequired();
        builder.Property(c => c.ReferenceNumber).HasMaxLength(100);
        builder.Property(c => c.Description).HasMaxLength(2000);
        builder.Property(c => c.LastSeenLocation).HasMaxLength(300);
        builder.Property(c => c.LastSeenAtUtc);
        builder.Property(c => c.ValidUntilUtc);
        builder.Property(c => c.CreatedAtUtc);

        // Deleting a person removes their cases too.
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(c => c.PersonId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
