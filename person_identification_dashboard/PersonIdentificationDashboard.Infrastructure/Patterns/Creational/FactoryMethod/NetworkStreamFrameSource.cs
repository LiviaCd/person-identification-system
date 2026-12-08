using OpenCvSharp;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

public sealed class NetworkStreamFrameSource : OpenCvVideoFrameSource
{
    internal NetworkStreamFrameSource(VideoCapture capture)
        : base(capture)
    {
    }
}
