using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Alerts;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Domain.Cases;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class AlertRepositoryTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Person = Guid.NewGuid();
    private static readonly ActiveCase Case = new(Guid.NewGuid(), CaseType.Wanted, "A-1");

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AlertsDbContext _db;
    private readonly AlertRepository _alerts;

    public AlertRepositoryTests()
    {
        _connection.Open();
        _db = new AlertsDbContext(new DbContextOptionsBuilder<AlertsDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _alerts = new AlertRepository(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private Task See(int seconds, string camera = "camera 0") => _alerts.RecordAsync(
        new AlertSighting(new PersonIdentified(Person, "Test", 0.7, Now.AddSeconds(seconds), "Live video", camera), [Case]),
        CancellationToken.None);

    private Task<IReadOnlyList<CaseAlert>> Latest() => _alerts.LatestAsync(PersonIdentificationSystem.Domain.Organizations.Organization.DefaultId, CancellationToken.None);

    [Fact]
    public async Task RepeatedSightingsMakeOneAlert()
    {
        await See(0);
        await See(5);

        Assert.Equal(2, Assert.Single(await Latest()).Sightings);
    }

    [Fact]
    public async Task AMessageDeliveredTwiceCountsOnce()
    {
        await See(0);
        await See(0);

        Assert.Equal(1, Assert.Single(await Latest()).Sightings);
    }

    [Fact]
    public async Task EachCameraHasItsOwnAlert()
    {
        await See(0, "camera 0");
        await See(5, "camera 1");

        Assert.Equal(["camera 1", "camera 0"], (await Latest()).Select(a => a.Camera));
    }

    [Fact]
    public async Task ASightingMuchLaterIsANewAlert()
    {
        await See(0);
        await See(600);

        Assert.Equal(2, (await Latest()).Count);
    }

    [Fact]
    public async Task DeletingAPersonRemovesTheirAlerts()
    {
        await See(0);

        await _alerts.DeletePersonAsync(Person, CancellationToken.None);

        Assert.Empty(await Latest());
    }
}
