namespace PersonIdentificationDashboard.Application.Common.Interfaces;

/// <summary>
/// Port for turning a photo into a face embedding. Implemented in the Infrastructure
/// layer so the ML/model technology (ONNX Runtime, a cloud API, ...) can be swapped
/// without touching Application or Domain code.
/// </summary>
public interface IFaceRecognitionService
{
    Task<FaceExtractionResult> ExtractEmbeddingAsync(Stream imageStream, CancellationToken cancellationToken);

    /// <summary>
    /// Finds the faces in an already-decoded image (e.g. a video frame read straight from a
    /// camera) without identifying them. Much cheaper than generating embeddings.
    /// </summary>
    Task<IReadOnlyList<DetectedFace>> DetectFacesAsync(RawImageFrame frame, CancellationToken cancellationToken);

    /// <summary>Generates the embedding of one face returned by <see cref="DetectFacesAsync"/> for the same frame.</summary>
    Task<float[]> GenerateEmbeddingAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken);
}

/// <summary>
/// A single already-decoded image, as interleaved 24-bit RGB pixel bytes (3 bytes per pixel,
/// row-major, no row padding -- <c>PixelData.Length == Width * Height * 3</c>).
/// </summary>
public sealed record RawImageFrame(byte[] PixelData, int Width, int Height);

/// <summary>A rectangle in pixels.</summary>
public sealed record FaceBox(float X, float Y, float Width, float Height);

public sealed record FacePoint(float X, float Y);

/// <summary>Where a face is, plus the landmarks needed to align it before embedding.</summary>
public sealed record DetectedFace(FaceBox Box, IReadOnlyList<FacePoint> Landmarks);

/// <summary>
/// Result of trying to extract a face embedding from an image. <see cref="Embedding"/>
/// is only populated when <see cref="FaceDetected"/> is true.
/// </summary>
public sealed record FaceExtractionResult(bool FaceDetected, float[]? Embedding)
{
    public static FaceExtractionResult NotDetected { get; } = new(false, null);

    public static FaceExtractionResult Detected(float[] embedding) => new(true, embedding);
}
