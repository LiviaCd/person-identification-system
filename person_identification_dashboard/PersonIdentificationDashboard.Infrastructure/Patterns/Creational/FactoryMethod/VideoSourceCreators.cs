using OpenCvSharp;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Infrastructure.Video;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

// Factory Method: VideoSourceCreator holds what is common to opening any source, and each
// subclass decides which frame source to create.

public abstract class VideoSourceCreator
{
    /// <summary>Whether this creator handles the given source.</summary>
    public abstract bool CanOpen(string source);

    public IVideoFrameSource Open(string source)
    {
        var frameSource = CreateSource(source);
        if (!frameSource.IsOpened)
        {
            frameSource.Dispose();
            throw new VideoSourceNotAvailableException(source);
        }

        return frameSource;
    }

    /// <summary>The factory method.</summary>
    protected abstract OpenCvVideoFrameSource CreateSource(string source);
}

/// <summary>A webcam, given by its device index ("0", "1", ...).</summary>
public sealed class CameraSourceCreator : VideoSourceCreator
{
    public override bool CanOpen(string source) => int.TryParse(source, out _);

    protected override OpenCvVideoFrameSource CreateSource(string source) =>
        new CameraFrameSource(new VideoCapture(int.Parse(source)));
}

/// <summary>A video file on this server.</summary>
public sealed class VideoFileSourceCreator : VideoSourceCreator
{
    public override bool CanOpen(string source) => File.Exists(source);

    protected override OpenCvVideoFrameSource CreateSource(string source) =>
        new VideoFileFrameSource(new VideoCapture(source));
}

/// <summary>Anything else OpenCV understands, typically an RTSP or HTTP address.</summary>
public sealed class NetworkStreamSourceCreator : VideoSourceCreator
{
    public override bool CanOpen(string source) => true;

    protected override OpenCvVideoFrameSource CreateSource(string source) =>
        new NetworkStreamFrameSource(new VideoCapture(source));
}

public sealed class OpenCvVideoFrameSourceFactory : IVideoFrameSourceFactory
{
    // The order matters: the network stream creator accepts whatever the others did not.
    private static readonly VideoSourceCreator[] Creators =
        [new CameraSourceCreator(), new VideoFileSourceCreator(), new NetworkStreamSourceCreator()];

    public static VideoSourceCreator CreatorFor(string source) => Creators.First(c => c.CanOpen(source));

    public IVideoFrameSource Open(string source) => CreatorFor(source).Open(source);
}
