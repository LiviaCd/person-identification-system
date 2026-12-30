namespace PersonIdentificationSystem.Contracts.Vision;

/// <summary>
/// Message: a camera the Dashboard wants Vision to know. <paramref name="Source"/> is what Vision opens
/// (a device number, a stream URL or a file path) and may hold a password: never log it.
/// </summary>
public sealed record CameraRegistration(Guid Id, string Name, string Source);
