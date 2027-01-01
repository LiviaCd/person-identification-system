using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Application.Access;

public static class ZonePaths
{
    /// <summary>The zones with their full path, ordered by it, so each one follows its parent.</summary>
    public static IReadOnlyList<ZoneDto> From(IReadOnlyList<Zone> zones)
    {
        var byId = zones.ToDictionary(z => z.Id);
        string Path(Zone zone) => zone.ParentZoneId is { } id && byId.TryGetValue(id, out var parent)
            ? $"{Path(parent)} / {zone.Name}"
            : zone.Name;

        return zones
            .Select(z => new ZoneDto(z.Id, z.Name, z.Kind, z.ParentZoneId, Path(z)))
            .OrderBy(z => z.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
