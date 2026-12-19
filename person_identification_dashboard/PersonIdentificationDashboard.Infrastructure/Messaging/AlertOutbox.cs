using System.Text.Json;
using System.Threading.Channels;
using PersonIdentificationDashboard.Contracts.Alerts;

namespace PersonIdentificationDashboard.Infrastructure.Messaging;

/// <summary>
/// Holds messages in memory until the broker has confirmed them. A broker outage delays them; a
/// restart of the Dashboard during an outage loses them.
/// </summary>
public sealed class AlertOutbox : IAlertOutbox
{
    private readonly Channel<OutboxMessage> _messages = Channel.CreateUnbounded<OutboxMessage>();

    public ChannelReader<OutboxMessage> Messages => _messages.Reader;

    public void Add(AlertSighting sighting) => Write(AlertQueue.SightingType, sighting);

    public void Add(PersonDeleted deleted) => Write(AlertQueue.PersonDeletedType, deleted);

    private void Write<T>(string type, T message) =>
        _messages.Writer.TryWrite(new OutboxMessage(type, JsonSerializer.SerializeToUtf8Bytes(message)));
}
