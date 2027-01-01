namespace PersonIdentificationSystem.Domain.Access;

public interface IAccessGrantRepository
{
    Task<AccessGrant?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<AccessGrant>> GetByPersonAsync(Guid personId, CancellationToken cancellationToken);

    void Add(AccessGrant grant);

    void Remove(AccessGrant grant);
}
