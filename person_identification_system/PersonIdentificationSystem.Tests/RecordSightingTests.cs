using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Application.Identification;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Persistence;
using PersonIdentificationSystem.Persistence.Repositories;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class RecordSightingTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;
    private readonly IdentificationWorkflow _workflow;
    private readonly Events _events = new();

    public RecordSightingTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options, new FakeOrganization());
        _db.Database.EnsureCreated();
        _workflow = new IdentificationWorkflow(
            new PersonRepository(_db), new IdentificationAttemptRepository(_db), new UnitOfWork(_db), null!, _events,
            new CameraRepository(_db), new OrganizationRepository(_db), new FakeOrganization(), new SightingStrategies([new NoStrategy()]));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private sealed class Events : IIdentificationEventPublisher
    {
        public List<PersonIdentified> Seen { get; } = [];

        public Task NotifyAsync(PersonIdentified identified, CancellationToken cancellationToken)
        {
            Seen.Add(identified);
            return Task.CompletedTask;
        }
    }

    private sealed class NoStrategy : ISightingStrategy
    {
        public OrganizationMode Mode => OrganizationMode.PublicSafety;

        public Task HandleAsync(SightingContext context, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private Task Record(SightingRecorded sighting) => _workflow.RecordSightingAsync(sighting, CancellationToken.None);

    [Fact]
    public async Task ADeliveryRepeatedMakesOneHistoryRowAndOneEvent()
    {
        var person = Person.Register("Ada", null, Now);
        _db.Add(person);
        await _db.SaveChangesAsync();
        var sighting = new SightingRecorded(Guid.NewGuid(), person.Id, 0.8, Now, "camera 0");

        await Record(sighting);
        await Record(sighting);

        Assert.Equal(1, await _db.IdentificationAttempts.CountAsync());
        Assert.Equal("camera 0", Assert.Single(_events.Seen).Camera);
    }

    [Fact]
    public async Task TheCameraIdOfASightingIsSavedWithTheHistoryRow()
    {
        var person = Person.Register("Ada", null, Now);
        _db.Add(person);
        await _db.SaveChangesAsync();
        var cameraId = Guid.NewGuid();

        await Record(new SightingRecorded(Guid.NewGuid(), person.Id, 0.8, Now, "Entrance", cameraId));

        var attempt = await _db.IdentificationAttempts.SingleAsync();
        Assert.Equal(cameraId, attempt.CameraId);
        Assert.Equal("Entrance", attempt.Camera);
    }

    [Fact]
    public async Task ASightingOfADeletedPersonIsIgnored()
    {
        await Record(new SightingRecorded(Guid.NewGuid(), Guid.NewGuid(), 0.8, Now, "camera 0"));

        Assert.Equal(0, await _db.IdentificationAttempts.CountAsync());
        Assert.Empty(_events.Seen);
    }
}
