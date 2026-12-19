using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Strategy;

/// <summary>An alert as one role may see it. A null value is withheld from that role.</summary>
public sealed record AlertViewDto(
    CaseType? Type,
    string? ReferenceNumber,
    Guid? PersonId,
    string? FullName,
    double? Confidence,
    string Source,
    DateTimeOffset LastSeenAt,
    int Sightings,
    string? Camera = null);
