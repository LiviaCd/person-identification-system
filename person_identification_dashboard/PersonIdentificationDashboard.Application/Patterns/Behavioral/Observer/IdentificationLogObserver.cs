using PersonIdentificationDashboard.Contracts.Alerts;
using Microsoft.Extensions.Logging;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

/// <summary>Writes each recognition to the log, without the person's name.</summary>
public sealed class IdentificationLogObserver(ILogger<IdentificationLogObserver> logger) : IIdentificationObserver
{
    public Task OnPersonIdentifiedAsync(PersonIdentified identified, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Person {PersonId} recognized from {Source}, confidence {Confidence:F3}",
            identified.PersonId, identified.Source, identified.Confidence);
        return Task.CompletedTask;
    }
}
