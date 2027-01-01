namespace PersonIdentificationSystem.Contracts.Vision;

/// <summary>
/// Message: a camera the Dashboard wants Vision to know. <paramref name="Source"/> is what Vision opens
/// (a device number, a stream URL or a file path) and may hold a password: never log it.
/// Vision keeps a live session running for a camera that is <paramref name="Monitored"/>, and sends the picture of an unknown face only for one with
/// <paramref name="KeepUnknownFaces"/>.
/// </summary>
public sealed record CameraRegistration(Guid Id, string Name, string Source, bool Monitored = false, Guid OrganizationId = default, bool KeepUnknownFaces = false);
