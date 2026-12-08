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
