using PersonIdentificationSystem.Contracts.Messaging;
using PersonIdentificationSystem.Contracts.Recognition;

namespace PersonIdentificationSystem.Persistence.Outbox;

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
