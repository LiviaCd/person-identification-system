namespace PersonIdentificationSystem.Vision;

/// <summary>Give a video source, or the id of a camera the Dashboard registered.</summary>
public sealed record StartLiveSessionRequest(string? VideoSource, Guid? CameraId = null);
