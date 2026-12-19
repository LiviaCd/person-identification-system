using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonIdentificationDashboard.Persistence.Outbox;

namespace PersonIdentificationDashboard.Persistence.Configurations;

public sealed class OutboxEntryConfiguration : IEntityTypeConfiguration<OutboxEntry>
{
    public void Configure(EntityTypeBuilder<OutboxEntry> builder)
    {
        builder.ToTable("OutboxMessages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Destination).HasMaxLength(50).IsRequired();
        builder.Property(m => m.Type).HasMaxLength(100).IsRequired();
        builder.HasIndex(m => new { m.Destination, m.Id });
    }
}
