using FaceAiSharp;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.Singleton;

/// <summary>
/// Singleton: the face detection and embedding models are large and slow to load, so the process
/// holds exactly one copy. It is created on first use; <see cref="Lazy{T}"/> makes that safe when
/// several threads ask at once.
/// </summary>
public sealed class FaceModels
{
    private static readonly Lazy<FaceModels> LazyInstance = new(() => new FaceModels());

    private FaceModels()
    {
        Detector = FaceAiSharpBundleFactory.CreateFaceDetectorWithLandmarks();
        EmbeddingsGenerator = FaceAiSharpBundleFactory.CreateFaceEmbeddingsGenerator();
    }

    public static FaceModels Instance => LazyInstance.Value;

    public IFaceDetectorWithLandmarks Detector { get; }

    public IFaceEmbeddingsGenerator EmbeddingsGenerator { get; }
}
