namespace PersonIdentificationDashboard.Application.Common.Interfaces;

/// <summary>
/// Result of trying to extract a face embedding from an image. <see cref="Embedding"/>
/// is only populated when <see cref="FaceDetected"/> is true. <see cref="Thumbnail"/> is a small
/// JPEG of the face, for display only.
/// </summary>
public sealed record FaceExtractionResult(bool FaceDetected, float[]? Embedding, byte[]? Thumbnail = null)
{
    public static FaceExtractionResult NotDetected { get; } = new(false, null);

    public static FaceExtractionResult Detected(float[] embedding, byte[]? thumbnail = null) =>
        new(true, embedding, thumbnail);
}
