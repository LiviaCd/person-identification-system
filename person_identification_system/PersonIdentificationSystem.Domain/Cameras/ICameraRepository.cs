namespace PersonIdentificationSystem.Domain.Cameras;

public interface ICameraRepository
{
    Task<Camera?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>All cameras ordered by name.</summary>
    Task<IReadOnlyList<Camera>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Whether a camera already has this name, ignoring case. <paramref name="exceptId"/> skips one camera.</summary>
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken);

    void Add(Camera camera);

    void Remove(Camera camera);
}
