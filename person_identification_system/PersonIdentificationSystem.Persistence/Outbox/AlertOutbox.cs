using System.Text.Json;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Messaging;

namespace PersonIdentificationSystem.Persistence.Outbox;

public sealed class AlertOutbox(AppDbContext dbContext) : IAlertOutbox
{
    public void Add(AlertSighting sighting) => Add(AlertQueue.SightingType, sighting);

    public void Add(PersonDeleted deleted) => Add(AlertQueue.PersonDeletedType, deleted);

    private void Add<T>(string type, T message) =>
        dbContext.Set<OutboxEntry>().Add(new OutboxEntry
        {
            Destination = OutboxDestination.Alerts,
            Type = type,
            Body = JsonSerializer.SerializeToUtf8Bytes(message),
            CreatedAtUtc = DateTimeOffset.UtcNow,
        });
}
