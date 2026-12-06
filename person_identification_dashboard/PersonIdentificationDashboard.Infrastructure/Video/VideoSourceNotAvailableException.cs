namespace PersonIdentificationDashboard.Infrastructure.Video;

/// <summary>Raised when a camera index, stream URL, or video file cannot be opened for capture.</summary>
public sealed class VideoSourceNotAvailableException : InvalidOperationException
{
    public VideoSourceNotAvailableException(string source)
        : base($"Could not open video source '{source}'. Check the camera index, stream URL, or file path.")
    {
    }
}
