using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Faces;

namespace PersonIdentificationSystem.Recognition;

public sealed class RecognitionDbContext(DbContextOptions<RecognitionDbContext> options) : DbContext(options), IUnitOfWork
{
    private const string SqliteProvider = "Microsoft.EntityFrameworkCore.Sqlite";

    public DbSet<FaceTemplate> FaceTemplates => Set<FaceTemplate>();

    Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) => SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new FaceTemplateConfiguration());

    // PostgreSQL stores DateTimeOffset as timestamptz. SQLite, which the tests use, cannot order or
    // compare it server-side, so there it is stored as a sortable binary representation.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        if (Database.ProviderName == SqliteProvider)
        {
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
        }
    }
}
