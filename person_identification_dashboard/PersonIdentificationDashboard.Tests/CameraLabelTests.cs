using PersonIdentificationDashboard.Application.Identification;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

public sealed class CameraLabelTests
{
    [Theory]
    [InlineData("0", "camera 0")]
    [InlineData("rtsp://user:secret@10.0.0.5:554/stream1?token=abc", "rtsp://10.0.0.5:554/stream1")]
    [InlineData("videos/entrance.mp4", "entrance.mp4")]
    public void TheLabelNeverCarriesCredentials(string source, string expected) =>
        Assert.Equal(expected, CameraLabel.From(source));
}
