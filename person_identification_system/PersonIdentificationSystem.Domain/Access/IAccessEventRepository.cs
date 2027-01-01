namespace PersonIdentificationSystem.Domain.Access;

public interface IAccessEventRepository
{
    /// <summary>The newest first.</summary>
    Task<IReadOnlyList<AccessEvent>> GetPageAsync(int skip, int take, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>Which of these events still have their picture.</summary>
    Task<IReadOnlySet<Guid>> WithImageAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken cancellationToken);

    Task<byte[]?> GetImageAsync(Guid eventId, CancellationToken cancellationToken);

    void Add(AccessEvent accessEvent, AccessEventImage? image);

    /// <summary>
    /// Removes the old pictures of one organization, whoever is asking. The events stay. Saved at once.
    /// </summary>
    Task<int> DeleteImagesBeforeAsync(Guid organizationId, DateTimeOffset before, CancellationToken cancellationToken);
}
