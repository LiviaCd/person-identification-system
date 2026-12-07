using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification;

/// <summary>
/// One face currently visible in a video session. <paramref name="Box"/> is relative to the frame
/// size (0 to 1) and <paramref name="Velocity"/> is in frame sizes per second. While
/// <paramref name="IsPending"/> is true the face has no verified identity yet;
/// <paramref name="IsLowQuality"/> means identification is waiting for a clearer view.
/// <paramref name="SimilarTo"/> names the person an unmatched face resembles when that name is
/// already taken by another face.
/// </summary>
public sealed record TrackedFaceDto(
    int TrackId,
    bool IsPending,
    bool IsLowQuality,
    bool IsMatch,
    Guid? PersonId,
    string? FullName,
    double Confidence,
    FaceBox Box,
    FacePoint Velocity,
    string? SimilarTo);
