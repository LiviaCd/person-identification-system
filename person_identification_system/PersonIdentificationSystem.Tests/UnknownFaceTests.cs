using Microsoft.Extensions.Logging.Abstractions;
using OpenCvSharp;
using PersonIdentificationSystem.Contracts.Imaging;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Vision.Cameras;
using PersonIdentificationSystem.Vision.Clients;
using PersonIdentificationSystem.Vision.Messaging;
using PersonIdentificationSystem.Vision.Sessions;
using PersonIdentificationSystem.Vision.Tracking;
using Xunit;

namespace PersonIdentificationSystem.Tests;

/// <summary>Vision sends the picture of a face only when nobody is recognized and the camera asks for it.</summary>
public sealed class UnknownFaceTests
{
    private static readonly Guid CameraId = Guid.NewGuid();
    private static readonly DetectedFace Face = new(new FaceBox(100, 100, 200, 200), []);

    // Pure red, in the RGB order of a frame.
    private static readonly RawImageFrame Frame = Red(640, 480);

    private static RawImageFrame Red(int width, int height)
    {
        var pixels = new byte[width * height * 3];
        for (var i = 0; i < pixels.Length; i += 3)
        {
            pixels[i] = 255;
        }

        return new RawImageFrame(pixels, width, height);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    public async Task ThePictureIsSentOnlyForAnUnknownFaceAtACameraThatKeepsThem(bool keeps, bool known, bool sent)
    {
        var registry = new CameraRegistry();
        registry.Set(new CameraRegistration(CameraId, "Door", "0", KeepUnknownFaces: keeps));
        var outbox = new Outbox();
        var identifier = new TrackIdentifier(
            new Identifier(known ? Guid.NewGuid() : null), new Names(), outbox, registry, TimeProvider.System,
            NullLogger<TrackIdentifier>.Instance);
        var tracker = new FaceTracker();
        tracker.Update([Face], DateTimeOffset.UtcNow);
        var request = tracker.NextToIdentify(DateTimeOffset.UtcNow, _ => true)!;

        var throttle = new AttemptLogThrottle(TimeSpan.FromSeconds(5));
        await identifier.IdentifyAsync(Frame, tracker, request, throttle, "Door", CameraId, Guid.NewGuid(), default);

        // One result that names nobody is not yet believed.
        Assert.Equal(known ? 1 : 0, outbox.Sightings.Count);
        if (!known)
        {
            var again = tracker.NextToIdentify(DateTimeOffset.UtcNow.AddSeconds(2), _ => true)!;
            await identifier.IdentifyAsync(Frame, tracker, again, throttle, "Door", CameraId, Guid.NewGuid(), default);
        }

        Assert.Equal(sent, Assert.Single(outbox.Sightings).FaceImage is not null);
    }

    [Fact]
    public void AFaceThatStaysUnreadableIsReportedOnce()
    {
        var tracker = new FaceTracker();
        var start = DateTimeOffset.UtcNow;
        var delay = TimeSpan.FromSeconds(3);
        tracker.Update([Face], start);
        Assert.Null(tracker.NextToIdentify(start, _ => false));

        Assert.Empty(tracker.TakeHidden(start.AddSeconds(2), delay));
        Assert.Single(tracker.TakeHidden(start.AddSeconds(3), delay));
        Assert.Empty(tracker.TakeHidden(start.AddSeconds(4), delay));
    }

    // Eyes 40 apart at height 100, mouth at 150; only the nose moves.
    [Theory]
    [InlineData(128, true)]
    [InlineData(105, false)]
    [InlineData(148, false)]
    public void AFaceSeenFromWellBelowOrAboveIsRefused(float noseY, bool level) =>
        Assert.Equal(level, FaceQuality.IsLevel([new(100, 100), new(140, 100), new(120, noseY), new(105, 150), new(135, 150)]));

    [Theory]
    [InlineData(100, 100, true)]
    [InlineData(-20, 100, false)]
    [InlineData(100, 400, false)]
    public void AFaceCutByTheEdgeIsRefused(float x, float y, bool whole) =>
        Assert.Equal(whole, FaceQuality.IsWhole(Frame, new(new FaceBox(x, y, 100, 100), [])));

    [Fact]
    public void TheThumbnailIsASmallJpegWithTheColoursOfTheFrame()
    {
        using var picture = Cv2.ImDecode(FaceThumbnail.From(Frame, Face), ImreadModes.Color);
        var pixel = picture.At<Vec3b>(picture.Rows / 2, picture.Cols / 2);

        Assert.Equal(256, Math.Max(picture.Width, picture.Height));
        Assert.True(pixel.Item2 > 240 && pixel.Item0 < 15, "red must stay red");
    }

    private sealed class Identifier(Guid? person) : IFaceIdentifier
    {
        public Task<FaceMatch> IdentifyAsync(RawImageFrame frame, DetectedFace face, Guid organizationId, CancellationToken cancellationToken) =>
            Task.FromResult(new FaceMatch(person, 0.8));
    }

    private sealed class Names : IPersonDirectory
    {
        public Task<string?> GetNameAsync(Guid personId, Guid organizationId, CancellationToken cancellationToken) =>
            Task.FromResult<string?>("Ada");
    }

    private sealed class Outbox : ISightingOutbox
    {
        public List<SightingRecorded> Sightings { get; } = [];

        public void Add(SightingRecorded sighting) => Sightings.Add(sighting);
    }
}
