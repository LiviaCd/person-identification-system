using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonIdentificationDashboard.Domain.Identification;
using PersonIdentificationDashboard.Domain.Cases;
using PersonIdentificationDashboard.Domain.Persons;
using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Person> Persons => Set<Person>();

    public DbSet<User> Users => Set<User>();

    public DbSet<CaseFile> CaseFiles => Set<CaseFile>();

    public DbSet<IdentificationAttempt> IdentificationAttempts => Set<IdentificationAttempt>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite cannot order or compare DateTimeOffset columns server-side; store them as a
        // sortable binary representation instead so ORDER BY works at the database level.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
