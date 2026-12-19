using Microsoft.EntityFrameworkCore;

namespace PersonIdentificationDashboard.Alerts;

public sealed class AlertsDbContext(DbContextOptions<AlertsDbContext> options) : DbContext(options)
{
    public DbSet<StoredAlert> Alerts => Set<StoredAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<StoredAlert>().HasIndex(a => new { a.CaseId, a.LastSeenAt });

    // SQLite cannot sort DateTimeOffset, so times are stored as UTC ticks.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
}
