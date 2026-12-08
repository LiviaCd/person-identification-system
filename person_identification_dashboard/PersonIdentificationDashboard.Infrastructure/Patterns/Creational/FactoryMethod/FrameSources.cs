using OpenCvSharp;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

public sealed class CameraFrameSource : OpenCvVideoFrameSource
{
    private const int CameraWidth = 640;
    private const int CameraHeight = 480;

    internal CameraFrameSource(VideoCapture capture)
        : base(capture)
    {
        if (IsOpened)
        {
            // Requests only: a camera or capture backend may ignore any of these.
            capture.Set(VideoCaptureProperties.FrameWidth, CameraWidth);
            capture.Set(VideoCaptureProperties.FrameHeight, CameraHeight);
            capture.Set(VideoCaptureProperties.BufferSize, 1);
        }
    }
}

/// <summary>A file can be read faster than it plays, so the reader has to pace it.</summary>
public sealed class VideoFileFrameSource : OpenCvVideoFrameSource
{
    internal VideoFileFrameSource(VideoCapture capture)
        : base(capture)
    {
        var fps = IsOpened ? capture.Fps : 0;
        FrameInterval = TimeSpan.FromSeconds(1 / (fps is > 0 and <= 240 ? fps : 25));
    }

    public override TimeSpan? FrameInterval { get; }
}

public sealed class NetworkStreamFrameSource : OpenCvVideoFrameSource
{
    internal NetworkStreamFrameSource(VideoCapture capture)
        : base(capture)
    {
    }
}
