using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;

/// <summary>
/// Tells Vision when a camera is registered, changed or removed. It reads the address itself, because
/// <see cref="CameraChange"/> does not carry it. A failed call is not retried here: the periodic
/// sync of the Dashboard brings Vision up to date.
/// </summary>
public sealed class VisionCameraObserver(ICameraRepository cameras, IVisionCameraClient vision) : ICameraObserver
{
    public async Task OnCameraChangedAsync(CameraChange change, CancellationToken cancellationToken)
    {
        switch (change.Kind)
        {
            case CameraChangeKind.Removed:
                await vision.RemoveAsync(change.CameraId, cancellationToken);
                break;

            case CameraChangeKind.Registered or CameraChangeKind.Updated:
                if (await cameras.GetByIdAsync(change.CameraId, cancellationToken) is { } camera)
                {
                    await vision.SetAsync(CameraRegistrations.From(camera), cancellationToken);
                }

                break;

            // A status change is the Dashboard's own business: Vision does not use it.
        }
    }
}
