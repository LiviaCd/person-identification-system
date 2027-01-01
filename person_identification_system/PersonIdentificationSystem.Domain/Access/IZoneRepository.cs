namespace PersonIdentificationSystem.Domain.Access;

public interface IZoneRepository
{
    Task<Zone?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>All zones ordered by name.</summary>
    Task<IReadOnlyList<Zone>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Whether the parent already has a zone with this name, ignoring case.</summary>
    Task<bool> NameExistsAsync(string name, Guid? parentZoneId, CancellationToken cancellationToken);

    /// <summary>Whether other zones or cameras are in this zone.</summary>
    Task<bool> IsUsedAsync(Guid id, CancellationToken cancellationToken);

    void Add(Zone zone);

    void Remove(Zone zone);
}
