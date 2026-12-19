using FaceAiSharp;
using Microsoft.Extensions.Logging;
using PersonIdentificationDashboard.Application.Recognition;
using PersonIdentificationDashboard.Contracts.Vision;
using PersonIdentificationDashboard.Infrastructure.Patterns.Creational.Singleton;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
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
public sealed class FaceAiSharpFaceRecognitionService : IFaceLocator, IFaceEmbedder
{
    private static readonly TimeSpan SlowDetection = TimeSpan.FromMilliseconds(200);

    /// <summary>Width of the frame copy used for live detection (320x240 for a 640x480 frame).</summary>
    private const int DetectionWidth = 320;

    /// <summary>Side of the square face picture kept for display, and the room left around the face.</summary>
    private const int ThumbnailSize = 96;
    private const float ThumbnailMargin = 0.35f;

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

        // Detection cost grows with pixel count, so it runs on a smaller copy. Results are scaled
        // back to the full frame, which identification still uses for alignment and embedding.
        var scale = Math.Min(1f, DetectionWidth / (float)frame.Width);
        if (scale < 1f)
        {
            image.Mutate(x => x.Resize(
                DetectionWidth,
                Math.Max(1, (int)MathF.Round(frame.Height * scale)),
                KnownResamplers.Triangle));
        }

        var timer = Stopwatch.StartNew();
        var faces = _detector.DetectFaces(image);
        _logger.Log(
            timer.Elapsed > SlowDetection ? LogLevel.Information : LogLevel.Debug,
            "Timing: face detection on {Width}x{Height} took {ElapsedMs} ms, {FaceCount} face(s)",
            image.Width, image.Height, timer.ElapsedMilliseconds, faces.Count);

        var inverse = 1f / scale;
        IReadOnlyList<DetectedFace> detected = faces
            .Where(f => f.Landmarks is { Count: > 0 })
            .Select(f => new DetectedFace(
                new FaceBox(f.Box.X * inverse, f.Box.Y * inverse, f.Box.Width * inverse, f.Box.Height * inverse),
                f.Landmarks!.Select(p => new FacePoint(p.X * inverse, p.Y * inverse)).ToArray()))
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

        // Aligning rewrites the image, so the picture of the face is cut out first.
        var thumbnail = CreateThumbnail(image, subject.Box);

        _embeddingsGenerator.AlignFaceUsingLandmarks(image, subject.Landmarks);
        var embedding = _embeddingsGenerator.GenerateEmbedding(image);

        return FaceExtractionResult.Detected(embedding, thumbnail);
    }

    /// <summary>A small square JPEG of the face with some room around it. Null if it cannot be made.</summary>
    private static byte[]? CreateThumbnail(Image<Rgb24> image, RectangleF box)
    {
        try
        {
            var side = Math.Max(box.Width, box.Height) * (1 + 2 * ThumbnailMargin);
            side = Math.Min(side, Math.Min(image.Width, image.Height));

            var centreX = box.X + box.Width / 2;
            var centreY = box.Y + box.Height / 2;
            var left = Math.Clamp(centreX - side / 2, 0, image.Width - side);
            var top = Math.Clamp(centreY - side / 2, 0, image.Height - side);

            var area = new Rectangle((int)left, (int)top, Math.Max(1, (int)side), Math.Max(1, (int)side));

            using var crop = image.Clone(x => x
                .Crop(area)
                .Resize(ThumbnailSize, ThumbnailSize, KnownResamplers.Lanczos3));

            using var output = new MemoryStream();
            crop.SaveAsJpeg(output, new JpegEncoder { Quality = 82 });
            return output.ToArray();
        }
        catch (Exception ex) when (ex is ImageProcessingException or ArgumentException or InvalidOperationException)
        {
            // The picture is only for display: enrolling the face must not fail because of it.
            return null;
        }
    }
}
