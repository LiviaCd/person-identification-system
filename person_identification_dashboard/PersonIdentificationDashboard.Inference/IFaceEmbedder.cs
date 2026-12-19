namespace PersonIdentificationDashboard.Inference;

/// <summary>
/// The embedding model, used only by the Recognition service.
/// </summary>
public interface IFaceEmbedder
{
    Task<FaceExtractionResult> ExtractEmbeddingAsync(Stream imageStream, CancellationToken cancellationToken);

    /// <summary>Generates the embedding of one face located in the same frame.</summary>
    Task<float[]> GenerateEmbeddingAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken);
}
