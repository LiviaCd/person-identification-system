namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;

public interface ICameraEventPublisher
{
    Task NotifyAsync(CameraChange change, CancellationToken cancellationToken);
}
