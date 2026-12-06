namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationHistory;

public sealed record IdentificationAttemptDto(
    Guid Id,
    Guid? MatchedPersonId,
    double? Confidence,
    string Outcome,
    DateTimeOffset AttemptedAtUtc);
