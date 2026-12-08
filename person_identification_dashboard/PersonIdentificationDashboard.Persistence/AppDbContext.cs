using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonIdentificationDashboard.Domain.Faces;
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

    /// <summary>
    /// Exposed only so <see cref="Repositories.PersonRepository"/> can query face templates
    /// across all persons for identification matching. Templates are still created and
    /// removed exclusively through the <see cref="Person"/> aggregate.
    /// </summary>
    internal DbSet<FaceTemplate> FaceTemplates => Set<FaceTemplate>();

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
