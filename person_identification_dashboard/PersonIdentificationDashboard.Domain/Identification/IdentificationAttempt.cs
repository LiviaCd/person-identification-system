using PersonIdentificationDashboard.Domain.Common;

namespace PersonIdentificationDashboard.Domain.Identification;

/// <summary>
/// An audit record of a single identification request: which person (if any)
/// matched the submitted face, and how confident the match was. Kept for
/// traceability; it does not store the submitted image.
/// </summary>
public sealed class IdentificationAttempt : Entity
{
    public Guid? MatchedPersonId { get; private set; }

    public double? Confidence { get; private set; }

    public IdentificationOutcome Outcome { get; private set; }

    public DateTimeOffset AttemptedAtUtc { get; private set; }

    private IdentificationAttempt(
        Guid? matchedPersonId,
        double? confidence,
        IdentificationOutcome outcome,
        DateTimeOffset attemptedAtUtc)
    {
        MatchedPersonId = matchedPersonId;
        Confidence = confidence;
        Outcome = outcome;
        AttemptedAtUtc = attemptedAtUtc;
    }

    /// <summary>Required by EF Core materialization.</summary>
    private IdentificationAttempt()
    {
    }

    public static IdentificationAttempt Matched(Guid personId, double confidence, DateTimeOffset nowUtc, Guid? id = null) =>
        new(personId, confidence, IdentificationOutcome.Matched, nowUtc) { Id = id ?? Guid.NewGuid() };

    public static IdentificationAttempt NoMatch(double? bestConfidence, DateTimeOffset nowUtc, Guid? id = null) =>
        new(null, bestConfidence, IdentificationOutcome.NoMatch, nowUtc) { Id = id ?? Guid.NewGuid() };
}
