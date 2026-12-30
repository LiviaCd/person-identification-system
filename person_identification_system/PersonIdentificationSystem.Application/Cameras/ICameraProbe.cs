using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Cameras;

/// <summary>
/// Adapter target: asks "can this camera be reached?" in the same way for every kind. Each adapter
/// in Infrastructure wraps a different API (TCP, HTTP, the file system) behind this interface.
/// </summary>
public interface ICameraProbe
{
    CameraKind Kind { get; }

    Task<CameraProbeResult> CheckAsync(string address, CancellationToken cancellationToken);
}
