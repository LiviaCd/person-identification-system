using OpenCvSharp;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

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
