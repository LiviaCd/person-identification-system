using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Contracts.Messaging;
using PersonIdentificationSystem.Contracts.Recognition;

namespace PersonIdentificationSystem.Persistence.Outbox;

public sealed class RecognitionOutbox(AppDbContext dbContext, ICurrentOrganization organization) : IRecognitionOutbox
{
    public void RemovePerson(Guid personId) =>
        dbContext.Set<OutboxEntry>().Add(new OutboxEntry
        {
            Destination = OutboxDestination.Recognition,
            Type = "RemovePerson",
            // Whose person it was, then the person: Recognition deletes only within an organization.
            Body = [.. (organization.Id ?? throw new InvalidOperationException("No organization.")).ToByteArray(), .. personId.ToByteArray()],
            CreatedAtUtc = DateTimeOffset.UtcNow,
        });
}
