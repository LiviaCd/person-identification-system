using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Alerts;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Faces;
using PersonIdentificationSystem.Domain.Identification;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Persistence;
using PersonIdentificationSystem.Persistence.Repositories;
using PersonIdentificationSystem.Recognition;
using Xunit;

namespace PersonIdentificationSystem.Tests;

/// <summary>What one organization saves, another must not see.</summary>
public sealed class OrganizationIsolationTests : IDisposable
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public OrganizationIsolationTests()
    {
        _connection.Open();
        using var db = Open(A);
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private AppDbContext Open(Guid? organizationId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options,
        new FakeOrganization(organizationId));

    [Fact]
    public async Task PersonsCasesAndHistoryStayInTheirOrganization()
    {
        var person = Person.Register("Ada Lovelace", "A-1", Now);
        await using (var db = Open(A))
        {
            db.Persons.Add(person);
            db.CaseFiles.Add(CaseFileBuilder.ForMissingPerson(person.Id, "Police").LastSeen("Here", Now).Build(Now));
            db.IdentificationAttempts.Add(IdentificationAttempt.Matched(person.Id, 0.9, Now, camera: "Door"));
            await db.SaveChangesAsync();
        }

        await using var other = Open(B);
        var persons = new PersonRepository(other);
        Assert.Null(await persons.GetByIdAsync(person.Id, default));
        Assert.Equal(0, await persons.CountAsync("ada", default));
        Assert.Empty(await new CaseFileRepository(other).GetByPersonAsync(person.Id, default));
        var attempts = new IdentificationAttemptRepository(other);
        Assert.Equal(0, await attempts.CountAsync(default));
        Assert.Empty(await attempts.GetCameraMatchesAsync(person.Id, Now.AddDays(-1), Now.AddDays(1), default));

        await using var own = Open(A);
        Assert.Equal(A, (await new PersonRepository(own).GetByIdAsync(person.Id, default))!.OrganizationId);
    }

    [Fact]
    public async Task WithoutAnOrganizationNothingIsReadAndNothingIsSaved()
    {
        await using (var db = Open(A))
        {
            db.Persons.Add(Person.Register("Ada Lovelace", null, Now));
            await db.SaveChangesAsync();
        }

        await using var unknown = Open(null);
        Assert.Equal(0, await unknown.Persons.CountAsync());
        unknown.Persons.Add(Person.Register("Nobody's", null, Now));
        await Assert.ThrowsAsync<InvalidOperationException>(() => unknown.SaveChangesAsync());
    }

    [Fact]
    public async Task FacesAreMatchedOnlyWithinAnOrganization()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new RecognitionDbContext(
            new DbContextOptionsBuilder<RecognitionDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var person = Guid.NewGuid();
        var faces = new FaceTemplateRepository(db);
        faces.Add(FaceTemplate.Create(A, person, FaceEmbedding.Create([1f, 0f]), Now));
        await db.SaveChangesAsync();

        Assert.Empty(await faces.GetAllAsync(B, default));
        Assert.Empty(await faces.GetByPersonsAsync(B, [person], default));
        Assert.Single(await faces.GetAllAsync(A, default));
    }

    [Fact]
    public async Task AlertsStayInTheirOrganization()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new AlertsDbContext(new DbContextOptionsBuilder<AlertsDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var alerts = new AlertRepository(db);
        await alerts.RecordAsync(
            new AlertSighting(
                new PersonIdentified(Guid.NewGuid(), "Ada", 0.9, Now, "Live video", "Street"),
                [new ActiveCase(Guid.NewGuid(), CaseType.Missing, null)],
                A),
            default);

        Assert.Empty(await alerts.LatestAsync(B, default));
        Assert.Single(await alerts.LatestAsync(A, default));
    }
}
