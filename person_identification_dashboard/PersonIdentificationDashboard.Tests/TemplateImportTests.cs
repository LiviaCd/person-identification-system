using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonIdentificationDashboard.Domain.Persons;
using PersonIdentificationDashboard.Persistence;
using PersonIdentificationDashboard.Recognition;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

public sealed class TemplateImportTests : IDisposable
{
    private readonly SqliteConnection _old = new("Data Source=:memory:");
    private readonly SqliteConnection _new = new("Data Source=:memory:");

    public TemplateImportTests()
    {
        _old.Open();
        _new.Open();
    }

    public void Dispose()
    {
        _old.Dispose();
        _new.Dispose();
    }

    [Fact]
    public async Task TemplatesInTheOldTableArriveOnceWithTheirIdentity()
    {
        var personId = Guid.NewGuid();
        var templateId = Guid.NewGuid();
        var enrolled = new DateTimeOffset(2026, 1, 10, 8, 30, 0, TimeSpan.Zero);
        await using var dashboard = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_old).Options);
        await dashboard.Database.MigrateAsync();
        var person = Person.Register("Ada", null, enrolled);
        dashboard.Add(person);
        await dashboard.SaveChangesAsync();
        personId = person.Id;
        var embedding = "[" + string.Join(",", Enumerable.Repeat("0.5", 512)) + "]";
        var time = (long)new DateTimeOffsetToBinaryConverter().ConvertToProvider(enrolled)!;
        await dashboard.Database.ExecuteSqlAsync(
            $"INSERT INTO FaceTemplates (Id, PersonId, Embedding, CreatedAtUtc) VALUES ({templateId}, {personId}, {embedding}, {time})");

        var rows = await new LegacyTemplateSource(dashboard).ReadAsync(CancellationToken.None);

        await using var db = new RecognitionDbContext(new DbContextOptionsBuilder<RecognitionDbContext>().UseSqlite(_new).Options);
        await db.Database.EnsureCreatedAsync();
        var recognition = new RecognitionService(null!, new FaceTemplateRepository(db), db, TimeProvider.System);
        await recognition.ImportAsync(rows, CancellationToken.None);
        await recognition.ImportAsync(rows, CancellationToken.None);

        var face = Assert.Single(await recognition.GetFacesAsync([personId], CancellationToken.None));
        Assert.Equal((templateId, enrolled), (face.TemplateId, face.EnrolledAtUtc));

        await recognition.RemovePersonAsync(personId, CancellationToken.None);
        Assert.Empty(await recognition.GetFacesAsync([personId], CancellationToken.None));
    }
}
