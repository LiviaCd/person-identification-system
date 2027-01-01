using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Application.Access;

/// <summary>A zone with the names that lead to it, such as "HQ / Floor 2".</summary>
public sealed record ZoneDto(Guid Id, string Name, ZoneKind Kind, Guid? ParentZoneId, string Path);
