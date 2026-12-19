namespace PersonIdentificationDashboard.Contracts.Messaging;

/// <summary>The messages the Dashboard has saved and not yet delivered.</summary>
public interface IOutboxStore
{
    /// <summary>The oldest first.</summary>
    Task<IReadOnlyList<OutboxMessage>> PendingAsync(string destination, int max, CancellationToken cancellationToken);

    Task RemoveAsync(long id, CancellationToken cancellationToken);
}
