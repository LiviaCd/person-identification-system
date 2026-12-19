using PersonIdentificationDashboard.Contracts.Imaging;

namespace PersonIdentificationDashboard.Contracts.Recognition;

/// <summary>A picture around one face, with the face's position and landmarks inside that picture.</summary>
public sealed record IdentifyFaceRequest(RawImageFrame Frame, DetectedFace Face);
