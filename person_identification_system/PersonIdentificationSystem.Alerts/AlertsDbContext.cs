using Microsoft.EntityFrameworkCore;

namespace PersonIdentificationSystem.Alerts;

public sealed class AlertsDbContext(DbContextOptions<AlertsDbContext> options) : DbContext(options)
{
    private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

    public DbSet<StoredAlert> Alerts => Set<StoredAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StoredAlert>().HasIndex(a => new { a.CaseId, a.LastSeenAt });
        modelBuilder.Entity<StoredAlert>().HasIndex(a => new { a.OrganizationId, a.LastSeenAt });
    }

    // PostgreSQL stores DateTimeOffset as timestamptz. SQLite, which the tests use, cannot sort it,
    // so there the times are stored as UTC ticks.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        if (Database.ProviderName == SqliteProvider)
        {
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
        }
    }
}
