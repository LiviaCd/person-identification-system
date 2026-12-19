using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Faces;

namespace PersonIdentificationDashboard.Recognition;

public sealed class RecognitionDbContext(DbContextOptions<RecognitionDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<FaceTemplate> FaceTemplates => Set<FaceTemplate>();

    Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) => SaveChangesAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new FaceTemplateConfiguration());

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
}
