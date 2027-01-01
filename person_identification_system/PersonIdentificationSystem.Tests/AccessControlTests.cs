using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Application.Identification;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Persistence;
using PersonIdentificationSystem.Persistence.Repositories;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class AccessControlTests : IDisposable
{
    // Monday 10:00 in Chisinau, which is two hours ahead of UTC in winter.
    private static readonly DateTimeOffset Monday = new(2026, 1, 5, 8, 0, 0, TimeSpan.Zero);
    private static readonly byte[] Face = [0xFF, 0xD8, 1, 2, 3];

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Organization _company = Organization.Create("Company", OrganizationMode.AccessControl, Monday);
    private readonly AppDbContext _db;
    private readonly IdentificationWorkflow _workflow;
    private readonly Person _person = Person.Register("Ada", null, Monday);
    private readonly Zone _building = Zone.Create("HQ", ZoneKind.Building, null);
    private readonly Camera _door;

    public AccessControlTests()
    {
        _connection.Open();
        var current = new FakeOrganization(_company.Id);
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options, current);
        _db.Database.EnsureCreated();

        var floor = Zone.Create("Floor 1", ZoneKind.Floor, _building);
        _door = CameraBuilder.Named("Door").Webcam(0)
            .For(OrganizationMode.AccessControl).InZone(floor.Id, CameraDirection.Entry).Build(Monday);
        _db.AddRange(_company, _person, _building, floor, _door);
        _db.SaveChanges();

        var strategy = new AccessControlSightingStrategy(
            new ZoneRepository(_db), new AccessGrantRepository(_db), new AccessEventRepository(_db), new AccessOptions());
        _workflow = new IdentificationWorkflow(
            new PersonRepository(_db), new IdentificationAttemptRepository(_db), new UnitOfWork(_db), null!, new NoEvents(),
            new CameraRepository(_db), new OrganizationRepository(_db), current, new SightingStrategies([strategy]));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private sealed class NoEvents : IIdentificationEventPublisher
    {
        public Task NotifyAsync(PersonIdentified identified, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class Clock(DateTimeOffset now) : PersonIdentificationSystem.Application.Common.Interfaces.IDateTimeProvider
    {
        public DateTimeOffset UtcNow => now;
    }

    private void Grant(
        string? from = null, string? to = null, AccessDays days = AccessDays.WorkingDays,
        DateOnly? validFrom = null, DateOnly? validUntil = null)
    {
        _db.Add(AccessGrant.Create(
            _person.Id, _building.Id, days,
            from is null ? null : TimeOnly.Parse(from), to is null ? null : TimeOnly.Parse(to), validFrom, validUntil));
        _db.SaveChanges();
    }

    private async Task<AccessEvent> See(Guid? person, DateTimeOffset at, double confidence = 0.8, byte[]? face = null)
    {
        var id = Guid.NewGuid();
        await _workflow.RecordSightingAsync(
            new SightingRecorded(id, person, confidence, at, "Door", _door.Id, _company.Id, face), default);
        return await _db.AccessEvents.AsNoTracking().SingleAsync(e => e.Id == id);
    }

    [Fact]
    public async Task AGrantOnTheBuildingAllowsTheDoorsOfItsFloors()
    {
        Grant("09:00", "11:00");

        var seen = await See(_person.Id, Monday);

        Assert.Equal((AccessDecision.Allowed, (AccessDenialReason?)null), (seen.Decision, seen.Reason));
        Assert.Equal(("HQ / Floor 1", CameraDirection.Entry), (seen.Zone, seen.Direction!.Value));
    }

    [Fact]
    public async Task EachRuleGivesItsReason()
    {
        Assert.Equal(AccessDenialReason.UnknownPerson, (await See(null, Monday)).Reason);
        Assert.Equal(AccessDenialReason.LowConfidence, (await See(_person.Id, Monday, confidence: 0.45)).Reason);
        Assert.Equal(AccessDenialReason.NoAccessToZone, (await See(_person.Id, Monday)).Reason);

        // Hours are local: 08:00 UTC is 10:00, past this interval.
        Grant("07:00", "09:00");
        Assert.Equal(AccessDenialReason.OutsideSchedule, (await See(_person.Id, Monday)).Reason);

        Grant(validUntil: new DateOnly(2026, 1, 4));
        Assert.Equal(AccessDenialReason.Expired, (await See(_person.Id, Monday)).Reason);
    }

    [Fact]
    public async Task AHiddenFaceIsRefusedAndItsPictureKept()
    {
        var id = Guid.NewGuid();

        await _workflow.RecordSightingAsync(
            new SightingRecorded(id, null, 0, Monday, "Door", _door.Id, _company.Id, Face, FaceHidden: true), default);

        Assert.Equal(AccessDenialReason.FaceNotVisible, (await _db.AccessEvents.SingleAsync()).Reason);
        Assert.Equal(1, await _db.AccessEventImages.CountAsync());
        Assert.Null((await _db.IdentificationAttempts.SingleAsync()).Confidence);
    }

    [Fact]
    public async Task AGrantThatStartsLaterIsNotValidYet()
    {
        Grant(validFrom: new DateOnly(2026, 1, 6));

        Assert.Equal(AccessDenialReason.NotYetValid, (await See(_person.Id, Monday)).Reason);
    }

    [Fact]
    public async Task ANightShiftBelongsToTheDayItStartsOn()
    {
        Grant("22:00", "06:00", AccessDays.Monday);
        var mondayNight = new DateTimeOffset(2026, 1, 5, 23, 0, 0, TimeSpan.Zero); // Tuesday 01:00 local

        Assert.Equal(AccessDecision.Allowed, (await See(_person.Id, mondayNight)).Decision);
        Assert.Equal(AccessDecision.Denied, (await See(_person.Id, mondayNight.AddDays(-1))).Decision);
    }

    [Fact]
    public async Task ADeliveryRepeatedMakesOneEvent()
    {
        var sighting = new SightingRecorded(Guid.NewGuid(), null, 0.1, Monday, "Door", _door.Id, _company.Id, Face);

        await _workflow.RecordSightingAsync(sighting, default);
        await _workflow.RecordSightingAsync(sighting, default);

        Assert.Equal(1, await _db.AccessEvents.CountAsync());
        Assert.Equal(1, await _db.AccessEventImages.CountAsync());
        Assert.Equal(_door.Id, (await _db.IdentificationAttempts.SingleAsync()).CameraId);
    }

    [Fact]
    public async Task OnlyAnUnknownFaceIsKeptAndOnlyForThePeriodOfTheOrganization()
    {
        var known = await See(_person.Id, Monday, face: Face);
        var unknown = await See(null, Monday, face: Face);
        var events = new AccessEventRepository(_db);

        Assert.Null(await events.GetImageAsync(known.Id, default));
        Assert.Equal(Face, await events.GetImageAsync(unknown.Id, default));

        Task<int> RemoveAfter(int days) => new UnknownImageRetention(
            new OrganizationRepository(_db), events, new Clock(Monday.AddDays(days))).RemoveExpiredAsync(default);

        Assert.Equal(0, await RemoveAfter(29));
        Assert.Equal(1, await RemoveAfter(31));
        Assert.Equal(2, await _db.AccessEvents.CountAsync());
    }
}
