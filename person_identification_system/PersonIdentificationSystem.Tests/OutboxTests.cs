using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Messaging;
using PersonIdentificationSystem.Persistence;
using PersonIdentificationSystem.Persistence.Outbox;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class OutboxTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;

    public OutboxTests()
    {
        _connection.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options, new FakeOrganization());
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private Task<IReadOnlyList<OutboxMessage>> Pending() =>
        new OutboxStore(_db).PendingAsync(OutboxDestination.Alerts, 10, CancellationToken.None);

    [Fact]
    public async Task AMessageExistsOnlyOnceTheCallerSaves()
    {
        new AlertOutbox(_db, new FakeOrganization()).Add(new PersonDeleted(Guid.NewGuid()));
        Assert.Empty(await Pending());

        await _db.SaveChangesAsync();

        Assert.Equal(AlertQueue.PersonDeletedType, Assert.Single(await Pending()).Type);
    }

    [Fact]
    public async Task ADeliveredMessageIsNotPendingAnyMore()
    {
        new AlertOutbox(_db, new FakeOrganization()).Add(new PersonDeleted(Guid.NewGuid()));
        await _db.SaveChangesAsync();

        await new OutboxStore(_db).RemoveAsync(Assert.Single(await Pending()).Id, CancellationToken.None);

        Assert.Empty(await Pending());
    }
}
