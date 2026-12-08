using OpenCvSharp;
using PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;
using PersonIdentificationDashboard.Infrastructure.Video;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

public sealed class VideoSourceCreatorTests
{
    [Theory]
    [InlineData("0", typeof(CameraSourceCreator))]
    [InlineData("rtsp://example.invalid/stream", typeof(NetworkStreamSourceCreator))]
    public void EachSourceGetsItsCreator(string source, Type creator) =>
        Assert.IsType(creator, OpenCvVideoFrameSourceFactory.CreatorFor(source));

    [Fact]
    public void VideoFileIsReadAtItsOwnFrameRate()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.avi");
        try
        {
            using (var writer = new VideoWriter(path, FourCC.MJPG, 10, new Size(64, 48)))
            using (var image = new Mat(48, 64, MatType.CV_8UC3, Scalar.Gray))
            {
                writer.Write(image);
            }

            using var source = new OpenCvVideoFrameSourceFactory().Open(path);

            Assert.IsType<VideoFileFrameSource>(source);
            Assert.Equal(TimeSpan.FromMilliseconds(100), source.FrameInterval);
            Assert.True(source.TryReadFrame(out var frame));
            Assert.Equal(64, frame.Raw.Width);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SourceThatCannotBeOpenedIsRejected() =>
        Assert.Throws<VideoSourceNotAvailableException>(
            () => new OpenCvVideoFrameSourceFactory().Open("no-such-file.avi"));
}
