using PersonIdentificationDashboard.Contracts.Alerts;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

/// <summary>
/// Sends a recognition to Alerts, but only for a person with an active case: nobody else's name
/// leaves the Dashboard.
/// </summary>
public sealed class AlertPublishingObserver(IActiveCaseProvider cases, IAlertOutbox outbox) : IIdentificationObserver
{
    public async Task OnPersonIdentifiedAsync(PersonIdentified identified, CancellationToken cancellationToken)
    {
        var active = await cases.GetActiveAsync(identified.PersonId, identified.At, cancellationToken);
        if (active.Count > 0)
        {
            outbox.Add(new AlertSighting(identified, active));
        }
    }
}
