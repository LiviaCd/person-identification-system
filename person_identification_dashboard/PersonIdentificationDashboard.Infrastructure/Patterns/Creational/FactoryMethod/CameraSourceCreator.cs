using OpenCvSharp;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

/// <summary>A webcam, given by its device index ("0", "1", ...).</summary>
public sealed class CameraSourceCreator : VideoSourceCreator
{
    public override bool CanOpen(string source) => int.TryParse(source, out _);

    protected override OpenCvVideoFrameSource CreateSource(string source) =>
        new CameraFrameSource(new VideoCapture(int.Parse(source)));
}
