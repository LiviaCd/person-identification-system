using FaceAiSharp;
using Microsoft.Extensions.Logging;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Infrastructure.Patterns.Creational.Singleton;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Diagnostics;

namespace PersonIdentificationDashboard.Infrastructure.FaceRecognition;

/// <summary>
/// Turns a photo into a face embedding using FaceAiSharp, a .NET wrapper around ONNX Runtime
/// that ships its own pretrained models (SCRFD for detection, ArcFace for embeddings) via
/// the FaceAiSharp.Bundle NuGet package. Unlike a hand-rolled ONNX pipeline, this performs
/// real face detection and landmark-based alignment before generating the embedding, so it
/// works on arbitrary photos, not just pre-cropped face images.
///
/// For enrollment and identification photos, where one person is expected, the most confident
/// face is treated as the subject. For video, detection and embedding are separate steps so that
/// every face can be located often and identified only when needed.
/// </summary>
public sealed class FaceAiSharpFaceRecognitionService : IFaceRecognitionService
{
    private static readonly TimeSpan SlowDetection = TimeSpan.FromMilliseconds(200);

    private readonly IFaceDetectorWithLandmarks _detector;
    private readonly IFaceEmbeddingsGenerator _embeddingsGenerator;

    private readonly ILogger<FaceAiSharpFaceRecognitionService> _logger;

    public FaceAiSharpFaceRecognitionService(FaceModels models, ILogger<FaceAiSharpFaceRecognitionService> logger)
    {
        _logger = logger;
        _detector = models.Detector;
        _embeddingsGenerator = models.EmbeddingsGenerator;
    }

    public async Task<FaceExtractionResult> ExtractEmbeddingAsync(Stream imageStream, CancellationToken cancellationToken)
    {
        using var image = await Image.LoadAsync<Rgb24>(imageStream, cancellationToken);
        return ExtractEmbedding(image);
    }

    public Task<IReadOnlyList<DetectedFace>> DetectFacesAsync(RawImageFrame frame, CancellationToken cancellationToken)
    {
        using var image = Image.LoadPixelData<Rgb24>(frame.PixelData, frame.Width, frame.Height);

        var timer = Stopwatch.StartNew();
        var faces = _detector.DetectFaces(image);
        _logger.Log(
            timer.Elapsed > SlowDetection ? LogLevel.Information : LogLevel.Debug,
            "Timing: face detection on {Width}x{Height} took {ElapsedMs} ms, {FaceCount} face(s)",
            image.Width, image.Height, timer.ElapsedMilliseconds, faces.Count);

        IReadOnlyList<DetectedFace> detected = faces
            .Where(f => f.Landmarks is { Count: > 0 })
            .Select(f => new DetectedFace(
                new FaceBox(f.Box.X, f.Box.Y, f.Box.Width, f.Box.Height),
                f.Landmarks!.Select(p => new FacePoint(p.X, p.Y)).ToArray()))
            .ToArray();

        return Task.FromResult(detected);
    }

    public Task<float[]> GenerateEmbeddingAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken)
    {
        // Alignment rewrites the image in place, so it works on a fresh copy of the frame.
        using var image = Image.LoadPixelData<Rgb24>(frame.PixelData, frame.Width, frame.Height);

        var timer = Stopwatch.StartNew();
        _embeddingsGenerator.AlignFaceUsingLandmarks(image, face.Landmarks.Select(p => new PointF(p.X, p.Y)).ToArray());
        var embedding = _embeddingsGenerator.GenerateEmbedding(image);
        _logger.LogInformation("Timing: face embedding took {ElapsedMs} ms", timer.ElapsedMilliseconds);

        return Task.FromResult(embedding);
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
