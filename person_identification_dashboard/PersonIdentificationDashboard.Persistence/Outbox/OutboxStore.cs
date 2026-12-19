using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Contracts.Messaging;

namespace PersonIdentificationDashboard.Persistence.Outbox;

public sealed class OutboxStore(AppDbContext dbContext) : IOutboxStore
{
    public async Task<IReadOnlyList<OutboxMessage>> PendingAsync(
        string destination, int max, CancellationToken cancellationToken) =>
        await dbContext.Set<OutboxEntry>()
            .Where(m => m.Destination == destination)
            .OrderBy(m => m.Id)
            .Take(max)
            .Select(m => new OutboxMessage(m.Id, m.Type, m.Body))
            .ToListAsync(cancellationToken);

    public Task RemoveAsync(long id, CancellationToken cancellationToken) =>
        dbContext.Set<OutboxEntry>().Where(m => m.Id == id).ExecuteDeleteAsync(cancellationToken);
}
