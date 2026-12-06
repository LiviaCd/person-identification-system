using FaceAiSharp;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace PersonIdentificationDashboard.Infrastructure.FaceRecognition;

/// <summary>
/// Turns a photo into a face embedding using FaceAiSharp, a .NET wrapper around ONNX Runtime
/// that ships its own pretrained models (SCRFD for detection, ArcFace for embeddings) via
/// the FaceAiSharp.Bundle NuGet package. Unlike a hand-rolled ONNX pipeline, this performs
/// real face detection and landmark-based alignment before generating the embedding, so it
/// works on arbitrary photos, not just pre-cropped face images.
///
/// When several faces appear in one photo, the largest/most confident one is treated as the
/// subject; this is a reasonable default for enrollment and identification photos where one
/// person is expected to be in frame.
/// </summary>
public sealed class FaceAiSharpFaceRecognitionService : IFaceRecognitionService
{
    private readonly IFaceDetectorWithLandmarks _detector;
    private readonly IFaceEmbeddingsGenerator _embeddingsGenerator;

    public FaceAiSharpFaceRecognitionService(
        IFaceDetectorWithLandmarks detector,
        IFaceEmbeddingsGenerator embeddingsGenerator)
    {
        _detector = detector;
        _embeddingsGenerator = embeddingsGenerator;
    }

    public async Task<FaceExtractionResult> ExtractEmbeddingAsync(Stream imageStream, CancellationToken cancellationToken)
    {
        using var image = await Image.LoadAsync<Rgb24>(imageStream, cancellationToken);
        return ExtractEmbedding(image);
    }

    public Task<FaceExtractionResult> ExtractEmbeddingFromRawFrameAsync(RawImageFrame frame, CancellationToken cancellationToken)
    {
        using var image = Image.LoadPixelData<Rgb24>(frame.PixelData, frame.Width, frame.Height);
        return Task.FromResult(ExtractEmbedding(image));
    }

    private FaceExtractionResult ExtractEmbedding(Image<Rgb24> image)
    {
        var faces = _detector.DetectFaces(image);
        if (faces.Count == 0)
        {
            return FaceExtractionResult.NotDetected;
        }

        var subject = faces
            .OrderByDescending(f => f.Confidence ?? 0f)
            .ThenByDescending(f => f.Box.Width * f.Box.Height)
            .First();

        if (subject.Landmarks is null || subject.Landmarks.Count == 0)
        {
            return FaceExtractionResult.NotDetected;
        }

        _embeddingsGenerator.AlignFaceUsingLandmarks(image, subject.Landmarks);
        var embedding = _embeddingsGenerator.GenerateEmbedding(image);

        return FaceExtractionResult.Detected(embedding);
    }
}
