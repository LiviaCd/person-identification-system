namespace PersonIdentificationDashboard.Vision.Sessions;

/// <summary>Point-in-time view of a running live identification session, for polling clients.</summary>
public sealed record LiveSessionSnapshot(
    Guid SessionId,
    bool IsRunning,
    string? ErrorMessage,
    DateTimeOffset StartedAtUtc,
    int FramesProcessed,
    bool HasFrame,
    IReadOnlyList<TrackedFaceDto> LatestFaces,
    DateTimeOffset? LatestResultAtUtc,
    double LatestFacesAgeMs);
