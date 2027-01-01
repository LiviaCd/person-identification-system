namespace PersonIdentificationSystem.Vision.Sessions;

/// <summary>
/// Runs identification continuously against a live video source (webcam, RTSP/HTTP stream,
/// or file) in the background, re-using the same per-photo identification pipeline on a
/// sampled interval. Sessions are in-memory and ephemeral
/// since a live feed is operational state, not business data worth persisting.
/// </summary>
public interface ILiveIdentificationSessionManager
{
    /// <summary>
    /// Opens <paramref name="videoSource"/> and starts identifying in the background. Throws if the source cannot be opened.
    /// A camera that already has a running session, or is being opened, is not connected to again: that session is returned.
    /// </summary>
    Guid StartSession(string videoSource, Guid? cameraId = null, string? label = null, Guid organizationId = default);

    /// <summary>Whose session it is, or null if the id is unknown.</summary>
    Guid? FindOrganization(Guid sessionId);

    /// <summary>The session that is running for this camera, or null when there is none.</summary>
    Guid? FindRunningSession(Guid cameraId);

    /// <summary>Stops every session that was opened from this camera and returns how many there were.</summary>
    int StopSessionsOfCamera(Guid cameraId);

    /// <summary>The latest frame and identification result for a session, or null if the id is unknown.</summary>
    LiveSessionSnapshot? GetSnapshot(Guid sessionId);

    /// <summary>The most recently captured frame as JPEG bytes, or null if none yet / unknown session.</summary>
    byte[]? GetLatestFrame(Guid sessionId);

    /// <summary>
    /// Yields JPEG frames as they are captured, until the session ends. A slow consumer skips
    /// frames instead of falling behind. Yields nothing for an unknown session.
    /// </summary>
    IAsyncEnumerable<byte[]> StreamFramesAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>Stops and disposes a session. Returns false if the id was unknown.</summary>
    bool StopSession(Guid sessionId);
}
