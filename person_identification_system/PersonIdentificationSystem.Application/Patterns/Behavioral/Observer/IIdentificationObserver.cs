using PersonIdentificationSystem.Contracts.Alerts;
namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;

/// <summary>Observer: something that reacts when an enrolled person is recognized.</summary>
public interface IIdentificationObserver
{
    Task OnPersonIdentifiedAsync(PersonIdentified identified, CancellationToken cancellationToken);
}
