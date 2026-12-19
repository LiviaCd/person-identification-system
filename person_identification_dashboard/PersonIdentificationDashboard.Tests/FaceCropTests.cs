using PersonIdentificationDashboard.Infrastructure.Recognition;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

public sealed class FaceCropTests
{
    // Each pixel stores its own position, so a crop shows where it came from.
    private static RawImageFrame Frame()
    {
        var pixels = new byte[200 * 100 * 3];
        for (var i = 0; i < 200 * 100; i++)
        {
            pixels[i * 3] = (byte)(i % 200);
            pixels[i * 3 + 1] = (byte)(i / 200);
        }

        return new RawImageFrame(pixels, 200, 100);
    }

    [Fact]
    public void TheCropKeepsTheFaceAndItsLandmarksInPlace()
    {
        var face = new DetectedFace(new FaceBox(100, 40, 20, 20), [new FacePoint(105, 45)]);

        var crop = FaceCrop.Around(Frame(), face);

        Assert.Equal((50, 50), (crop.Frame.Width, crop.Frame.Height));
        Assert.Equal(new FacePoint(20, 20), crop.Face.Landmarks[0]);
        Assert.Equal(new byte[] { 85, 25 }, crop.Frame.PixelData.Take(2));
    }

    [Fact]
    public void AFaceAtTheEdgeStaysInsideTheFrame()
    {
        var face = new DetectedFace(new FaceBox(-5, 80, 30, 30), []);

        var crop = FaceCrop.Around(Frame(), face);

        Assert.Equal(crop.Frame.Width * crop.Frame.Height * 3, crop.Frame.PixelData.Length);
        Assert.InRange(crop.Frame.Height, 1, 100);
    }
}
