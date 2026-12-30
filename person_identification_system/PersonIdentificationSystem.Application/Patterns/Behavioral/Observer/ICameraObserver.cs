namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;

/// <summary>Observer: something that reacts when a camera is registered, changed, removed or checked.</summary>
public interface ICameraObserver
{
    Task OnCameraChangedAsync(CameraChange change, CancellationToken cancellationToken);
}
