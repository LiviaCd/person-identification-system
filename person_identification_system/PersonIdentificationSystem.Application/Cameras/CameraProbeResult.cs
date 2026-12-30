namespace PersonIdentificationSystem.Application.Cameras;

/// <summary>The answer of a check. The message never repeats the address.</summary>
public sealed record CameraProbeResult(bool Reachable, string? Message = null);
