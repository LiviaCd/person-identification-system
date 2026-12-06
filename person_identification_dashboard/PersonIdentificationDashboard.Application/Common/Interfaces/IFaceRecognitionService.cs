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
    /// Same as <see cref="ExtractEmbeddingAsync"/>, but takes an image that is already decoded
    /// into raw pixels. Lets a caller that already has decoded pixel data (e.g. a video frame
    /// read straight from a camera) skip an otherwise pointless encode/decode round trip
    /// through a compressed image format.
    /// </summary>
    Task<FaceExtractionResult> ExtractEmbeddingFromRawFrameAsync(RawImageFrame frame, CancellationToken cancellationToken);
}

/// <summary>
/// A single already-decoded image, as interleaved 24-bit RGB pixel bytes (3 bytes per pixel,
/// row-major, no row padding -- <c>PixelData.Length == Width * Height * 3</c>).
/// </summary>
public sealed record RawImageFrame(byte[] PixelData, int Width, int Height);

/// <summary>
/// Result of trying to extract a face embedding from an image. <see cref="Embedding"/>
/// is only populated when <see cref="FaceDetected"/> is true.
/// </summary>
public sealed record FaceExtractionResult(bool FaceDetected, float[]? Embedding)
{
    public static FaceExtractionResult NotDetected { get; } = new(false, null);

    public static FaceExtractionResult Detected(float[] embedding) => new(true, embedding);
}
