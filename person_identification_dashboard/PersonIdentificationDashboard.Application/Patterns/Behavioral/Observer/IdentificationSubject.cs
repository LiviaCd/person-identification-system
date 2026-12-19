using PersonIdentificationDashboard.Contracts.Alerts;
using Microsoft.Extensions.Logging;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

/// <summary>
/// Observer: the subject. It tells every attached observer about a recognized person, without
/// knowing what they do with it. One observer failing does not stop the others or the identification.
/// </summary>
public sealed class IdentificationSubject : IIdentificationEventPublisher
{
    private readonly List<IIdentificationObserver> _observers = [];
    private readonly ILogger<IdentificationSubject> _logger;

    public IdentificationSubject(IEnumerable<IIdentificationObserver> observers, ILogger<IdentificationSubject> logger)
    {
        _logger = logger;
        foreach (var observer in observers)
        {
            Attach(observer);
        }
    }

    public void Attach(IIdentificationObserver observer) => _observers.Add(observer);

    public void Detach(IIdentificationObserver observer) => _observers.Remove(observer);

    public async Task NotifyAsync(PersonIdentified identified, CancellationToken cancellationToken)
    {
        foreach (var observer in _observers.ToList())
        {
            try
            {
                await observer.OnPersonIdentifiedAsync(identified, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Observer {Observer} failed", observer.GetType().Name);
            }
        }
    }
}
