using Microsoft.Extensions.Logging;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;

/// <summary>
/// Observer: the subject. It tells every attached observer about a camera change, without knowing
/// what they do with it. One observer failing does not stop the others or the change itself.
/// </summary>
public sealed class CameraSubject : ICameraEventPublisher
{
    private readonly List<ICameraObserver> _observers = [];
    private readonly ILogger<CameraSubject> _logger;

    public CameraSubject(IEnumerable<ICameraObserver> observers, ILogger<CameraSubject> logger)
    {
        _logger = logger;
        foreach (var observer in observers)
        {
            Attach(observer);
        }
    }

    public void Attach(ICameraObserver observer) => _observers.Add(observer);

    public void Detach(ICameraObserver observer) => _observers.Remove(observer);

    public async Task NotifyAsync(CameraChange change, CancellationToken cancellationToken)
    {
        foreach (var observer in _observers.ToList())
        {
            try
            {
                await observer.OnCameraChangedAsync(change, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Camera observer {Observer} failed", observer.GetType().Name);
            }
        }
    }
}
