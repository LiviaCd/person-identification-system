using OpenCvSharp;

namespace PersonIdentificationDashboard.Vision.Patterns.Creational.FactoryMethod;

/// <summary>Anything else OpenCV understands, typically an RTSP or HTTP address.</summary>
public sealed class NetworkStreamSourceCreator : VideoSourceCreator
{
    public override bool CanOpen(string source) => true;

    protected override OpenCvVideoFrameSource CreateSource(string source) =>
        new NetworkStreamFrameSource(new VideoCapture(source));
}
