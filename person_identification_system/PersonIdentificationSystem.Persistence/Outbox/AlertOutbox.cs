using PersonIdentificationSystem.Application.Common.Interfaces;
using System.Text.Json;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Messaging;

namespace PersonIdentificationSystem.Persistence.Outbox;

public sealed class AlertOutbox(AppDbContext dbContext, ICurrentOrganization organization) : IAlertOutbox
{
    public void Add(AlertSighting sighting) => Add(AlertQueue.SightingType, sighting with
    {
        OrganizationId = organization.Id ?? throw new InvalidOperationException("No organization."),
    });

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
