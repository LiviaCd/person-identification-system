namespace PersonIdentificationDashboard.Application.Common.Interfaces;

public interface IVideoFrameSourceFactory
{
    /// <summary>
    /// Opens a video source. <paramref name="source"/> is either a camera device index
    /// ("0", "1", ...), an RTSP/HTTP URL, or a path to a video file.
    /// </summary>
    IVideoFrameSource Open(string source);
}
