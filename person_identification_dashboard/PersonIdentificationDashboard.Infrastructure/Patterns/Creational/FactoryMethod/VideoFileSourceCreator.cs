using OpenCvSharp;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

/// <summary>A video file on this server.</summary>
public sealed class VideoFileSourceCreator : VideoSourceCreator
{
    public override bool CanOpen(string source) => File.Exists(source);

    protected override OpenCvVideoFrameSource CreateSource(string source) =>
        new VideoFileFrameSource(new VideoCapture(source));
}
