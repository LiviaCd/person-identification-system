using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>A possible sighting of a person with an active case. Someone still has to verify it.</summary>
public sealed record CaseAlert(
    Guid CaseId,
    CaseType Type,
    string? ReferenceNumber,
    Guid PersonId,
    string FullName,
    double Confidence,
    string Source,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt,
    int Sightings,
    string? Camera = null);
