using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Application.Cameras;

/// <summary>The Vision service, as far as cameras go. Every call may fail when Vision does not answer.</summary>
public interface IVisionCameraClient
{
    Task SetAsync(CameraRegistration camera, CancellationToken cancellationToken);

    Task RemoveAsync(Guid cameraId, CancellationToken cancellationToken);

    /// <summary>Tells Vision the whole list, so it also drops cameras it should no longer have.</summary>
    Task ReplaceAllAsync(IReadOnlyList<CameraRegistration> cameras, CancellationToken cancellationToken);
}
