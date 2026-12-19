namespace PersonIdentificationDashboard.Contracts.Imaging;

/// <summary>Where a face is, plus the landmarks needed to align it before embedding.</summary>
public sealed record DetectedFace(FaceBox Box, IReadOnlyList<FacePoint> Landmarks);
