namespace PersonIdentificationDashboard.Application.Recognition;

/// <summary>
/// The embedding model, used only inside Recognition. Implemented in the Infrastructure layer so the
/// model technology can be swapped without touching Application or Domain code.
/// </summary>
public interface IFaceEmbedder
{
    Task<FaceExtractionResult> ExtractEmbeddingAsync(Stream imageStream, CancellationToken cancellationToken);

    /// <summary>Generates the embedding of one face located in the same frame.</summary>
    Task<float[]> GenerateEmbeddingAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken);
}
