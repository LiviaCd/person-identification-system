using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationSystem.Domain.Faces;

namespace PersonIdentificationSystem.Recognition;

public sealed class FaceTemplateConfiguration : IEntityTypeConfiguration<FaceTemplate>
{
    public void Configure(EntityTypeBuilder<FaceTemplate> builder)
    {
        builder.ToTable("FaceTemplates");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.PersonId)
            .IsRequired();

        builder.Property(f => f.OrganizationId);
        builder.HasIndex(f => f.OrganizationId);

        builder.Property(f => f.CreatedAtUtc)
            .IsRequired();

        builder.Property(f => f.Thumbnail)
            .HasMaxLength(256_000);

        builder.Property(f => f.Embedding)
            .HasConversion(
                vector => JsonSerializer.Serialize(vector, JsonOptions),
                json => JsonSerializer.Deserialize<float[]>(json, JsonOptions) ?? Array.Empty<float>(),
                new ValueComparer<float[]>(
                    (a, b) => a!.SequenceEqual(b!),
                    v => v.Aggregate(0, (hash, value) => HashCode.Combine(hash, value)),
                    v => v.ToArray()))
            .HasColumnType("text")
            .IsRequired();
    }

    private static readonly JsonSerializerOptions JsonOptions = new();
}
