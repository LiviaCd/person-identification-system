namespace PersonIdentificationSystem.Domain.Cameras;

public interface ICameraRepository
{
    Task<Camera?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>All cameras ordered by name.</summary>
    Task<IReadOnlyList<Camera>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Whether a camera already has this name, ignoring case. <paramref name="exceptId"/> skips one camera.</summary>
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken);

    /// <summary>Every camera of every organization, for keeping Vision up to date.</summary>
    Task<IReadOnlyList<Camera>> GetAllOfAllOrganizationsAsync(CancellationToken cancellationToken);

    /// <summary>Whose camera it is, whoever is asking; null when there is no such camera.</summary>
    Task<Guid?> FindOrganizationAsync(Guid cameraId, CancellationToken cancellationToken);

    void Add(Camera camera);

    void Remove(Camera camera);
}
