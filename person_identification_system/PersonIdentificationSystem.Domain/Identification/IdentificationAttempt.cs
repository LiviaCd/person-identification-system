using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Common;

namespace PersonIdentificationSystem.Domain.Identification;

/// <summary>
/// An audit record of a single identification request: which person (if any)
/// matched the submitted face, and how confident the match was. Kept for
/// traceability; it does not store the submitted image.
/// </summary>
public sealed class IdentificationAttempt : Entity, IOrganizationOwned
{
    public Guid OrganizationId { get; private set; }

    public Guid? MatchedPersonId { get; private set; }

    public double? Confidence { get; private set; }

    public IdentificationOutcome Outcome { get; private set; }

    public DateTimeOffset AttemptedAtUtc { get; private set; }

    /// <summary>The camera that saw the face; null for a photo upload.</summary>
    public string? Camera { get; private set; }

    /// <summary>The registered camera that saw the face, when there is one. Unlike the name, it survives a rename.</summary>
    public Guid? CameraId { get; private set; }

    private IdentificationAttempt(
        Guid? matchedPersonId,
        double? confidence,
        IdentificationOutcome outcome,
        DateTimeOffset attemptedAtUtc,
        string? camera = null,
        Guid? cameraId = null)
    {
        MatchedPersonId = matchedPersonId;
        Confidence = confidence;
        Outcome = outcome;
        AttemptedAtUtc = attemptedAtUtc;
        Camera = camera;
        CameraId = cameraId;
    }

    /// <summary>Required by EF Core materialization.</summary>
    private IdentificationAttempt()
    {
    }

    public static IdentificationAttempt Matched(Guid personId, double confidence, DateTimeOffset nowUtc, Guid? id = null, string? camera = null, Guid? cameraId = null) =>
        new(personId, confidence, IdentificationOutcome.Matched, nowUtc, camera, cameraId) { Id = id ?? Guid.NewGuid() };

    public static IdentificationAttempt NoMatch(double? bestConfidence, DateTimeOffset nowUtc, Guid? id = null, string? camera = null, Guid? cameraId = null) =>
        new(null, bestConfidence, IdentificationOutcome.NoMatch, nowUtc, camera, cameraId) { Id = id ?? Guid.NewGuid() };
}
