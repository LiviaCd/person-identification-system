namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>Where recognitions are announced. A message broker can implement this later.</summary>
public interface IIdentificationEventPublisher
{
    Task NotifyAsync(PersonIdentified identified, CancellationToken cancellationToken);
}
