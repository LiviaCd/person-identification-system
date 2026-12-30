using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Identification;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

    public DbSet<Person> Persons => Set<Person>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Camera> Cameras => Set<Camera>();

    public DbSet<CaseFile> CaseFiles => Set<CaseFile>();

    public DbSet<IdentificationAttempt> IdentificationAttempts => Set<IdentificationAttempt>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // PostgreSQL stores DateTimeOffset as timestamptz. SQLite, which the tests use, cannot order
        // or compare it server-side, so there it is stored as a sortable binary representation.
        if (Database.ProviderName == SqliteProvider)
        {
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
