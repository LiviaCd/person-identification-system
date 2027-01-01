using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Application.Access;

public sealed record AccessGrantDto(
    Guid Id,
    Guid ZoneId,
    string Zone,
    AccessDays Days,
    TimeOnly? FromTime,
    TimeOnly? ToTime,
    DateOnly? ValidFrom,
    DateOnly? ValidUntil);
