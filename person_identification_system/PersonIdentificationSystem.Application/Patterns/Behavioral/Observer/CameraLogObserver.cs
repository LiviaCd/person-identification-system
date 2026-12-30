using Microsoft.Extensions.Logging;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;

/// <summary>Writes each camera change to the log, without the address.</summary>
public sealed class CameraLogObserver(ILogger<CameraLogObserver> logger) : ICameraObserver
{
    public Task OnCameraChangedAsync(CameraChange change, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Camera {CameraId} ({Name}, {Kind}): {Change}, now {Status}",
            change.CameraId, change.Name, change.CameraKind, change.Kind, change.Status);
        return Task.CompletedTask;
    }
}
