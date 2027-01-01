using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Identification;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentOrganization organization) : DbContext(options)
{
    private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

    // Read by the query filters each time a query runs. Empty matches no row.
    private Guid CurrentOrganizationId => organization.Id ?? Guid.Empty;

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<Person> Persons => Set<Person>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Camera> Cameras => Set<Camera>();

    public DbSet<Zone> Zones => Set<Zone>();

    public DbSet<AccessGrant> AccessGrants => Set<AccessGrant>();

    public DbSet<AccessEvent> AccessEvents => Set<AccessEvent>();

    public DbSet<AccessEventImage> AccessEventImages => Set<AccessEventImage>();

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

        // Accounts are not filtered: signing in looks one up before the organization is known.
        modelBuilder.Entity<Person>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        modelBuilder.Entity<Camera>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        modelBuilder.Entity<Zone>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        modelBuilder.Entity<AccessGrant>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        modelBuilder.Entity<AccessEvent>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        modelBuilder.Entity<AccessEventImage>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        modelBuilder.Entity<CaseFile>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
        modelBuilder.Entity<IdentificationAttempt>().HasQueryFilter(e => e.OrganizationId == CurrentOrganizationId);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        AssignOrganization();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        AssignOrganization();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    // In one place, so that nothing new can be saved without an owner.
    private void AssignOrganization()
    {
        foreach (var entry in ChangeTracker.Entries<IOrganizationOwned>().Where(e => e.State == EntityState.Added))
        {
            var property = entry.Property(e => e.OrganizationId);
            if (property.CurrentValue == Guid.Empty)
            {
                property.CurrentValue = organization.Id
                    ?? throw new InvalidOperationException("Cannot save data without knowing its organization.");
            }
        }
    }
}
