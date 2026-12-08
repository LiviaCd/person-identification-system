namespace PersonIdentificationDashboard.Application.Common.Interfaces;

/// <summary>
/// A connected video source (webcam index, RTSP/HTTP stream, or video file) that yields
/// frames one at a time. Implemented in Infrastructure so the capture technology (currently
/// OpenCvSharp) can change without touching Application or Domain code.
/// </summary>
public interface IVideoFrameSource : IDisposable
{
    /// <summary>
    /// Time between frames for sources that must be paced by the reader (video files). Null for
    /// live sources, where reading already blocks until the next frame arrives.
    /// </summary>
    TimeSpan? FrameInterval { get; }

    /// <summary>Reads the next available frame. Returns false at end of stream.</summary>
    bool TryReadFrame(out VideoFrame frame);
}
