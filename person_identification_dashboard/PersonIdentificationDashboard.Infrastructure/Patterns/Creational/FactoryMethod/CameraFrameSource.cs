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
