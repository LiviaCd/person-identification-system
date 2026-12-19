using FaceAiSharp;
using Microsoft.ML.OnnxRuntime;

namespace PersonIdentificationDashboard.Inference.Patterns.Creational.Singleton;

/// <summary>
/// Singleton: the face detection and embedding models are large and slow to load, so the process
/// holds exactly one copy. It is created on first use; <see cref="Lazy{T}"/> makes that safe when
/// several threads ask at once.
///
/// Detection runs every frame while identification runs beside it, so both models share the CPU.
/// By default each ONNX session starts a thread per core and the two fight for the same cores,
/// which slows detection down. Each session gets a fixed, smaller pool instead.
/// </summary>
public sealed class FaceModels
{
    private const int DetectorThreads = 4;
    private const int EmbeddingThreads = 4;

    private static readonly Lazy<FaceModels> LazyInstance = new(() => new FaceModels());

    private readonly Lazy<IFaceDetectorWithLandmarks> _detector =
        new(() => FaceAiSharpBundleFactory.CreateFaceDetectorWithLandmarks(CreateSessionOptions(DetectorThreads)));

    private readonly Lazy<IFaceEmbeddingsGenerator> _embeddingsGenerator =
        new(() => FaceAiSharpBundleFactory.CreateFaceEmbeddingsGenerator(CreateSessionOptions(EmbeddingThreads)));

    private FaceModels()
    {
    }

    public static FaceModels Instance => LazyInstance.Value;

    // Loaded separately: a service that only detects never loads the much larger embedding model.
    public IFaceDetectorWithLandmarks Detector => _detector.Value;

    public IFaceEmbeddingsGenerator EmbeddingsGenerator => _embeddingsGenerator.Value;

    private static SessionOptions CreateSessionOptions(int threads)
    {
        // Never ask for more threads than the machine has.
        var options = new SessionOptions
        {
            IntraOpNumThreads = Math.Min(threads, Environment.ProcessorCount),
            InterOpNumThreads = 1,
            ExecutionMode = ExecutionMode.ORT_SEQUENTIAL,
        };

        // Idle worker threads otherwise spin and burn cores that the other model needs.
        options.AddSessionConfigEntry("session.intra_op.allow_spinning", "0");
        return options;
    }
}
