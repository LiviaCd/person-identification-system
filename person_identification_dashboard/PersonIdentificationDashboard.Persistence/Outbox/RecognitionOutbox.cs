using PersonIdentificationDashboard.Contracts.Messaging;
using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Persistence.Outbox;

public sealed class RecognitionOutbox(AppDbContext dbContext) : IRecognitionOutbox
{
    public void RemovePerson(Guid personId) =>
        dbContext.Set<OutboxEntry>().Add(new OutboxEntry
        {
            Destination = OutboxDestination.Recognition,
            Type = "RemovePerson",
            Body = personId.ToByteArray(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
        });
}
