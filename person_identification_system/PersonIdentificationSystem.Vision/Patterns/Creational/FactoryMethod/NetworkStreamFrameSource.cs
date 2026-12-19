using OpenCvSharp;

namespace PersonIdentificationSystem.Vision.Patterns.Creational.FactoryMethod;

public sealed class NetworkStreamFrameSource : OpenCvVideoFrameSource
{
    internal NetworkStreamFrameSource(VideoCapture capture)
        : base(capture)
    {
    }
}
