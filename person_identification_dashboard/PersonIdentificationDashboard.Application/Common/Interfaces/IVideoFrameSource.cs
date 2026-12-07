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

public interface IVideoFrameSourceFactory
{
    /// <summary>
    /// Opens a video source. <paramref name="source"/> is either a camera device index
    /// ("0", "1", ...), an RTSP/HTTP URL, or a path to a video file.
    /// </summary>
    IVideoFrameSource Open(string source);
}

/// <summary>
/// One captured video frame in two representations: JPEG bytes for serving a live preview
/// over HTTP, and already-decoded raw pixels for feeding face recognition directly, without
/// re-decoding the JPEG.
/// </summary>
public sealed record VideoFrame(byte[] JpegBytes, RawImageFrame Raw);
