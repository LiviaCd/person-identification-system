namespace PersonIdentificationDashboard.Application.Common.Interfaces;

/// <summary>
/// Result of trying to extract a face embedding from an image. <see cref="Embedding"/>
/// is only populated when <see cref="FaceDetected"/> is true.
/// </summary>
public sealed record FaceExtractionResult(bool FaceDetected, float[]? Embedding)
{
    public static FaceExtractionResult NotDetected { get; } = new(false, null);

    public static FaceExtractionResult Detected(float[] embedding) => new(true, embedding);
}
