using PersonIdentificationDashboard.Contracts.Alerts;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

/// <summary>Raises an alert for each active case of the recognized person.</summary>
public sealed class CaseAlertObserver(IActiveCaseProvider cases, AlertStore alerts) : IIdentificationObserver
{
    public async Task OnPersonIdentifiedAsync(PersonIdentified identified, CancellationToken cancellationToken)
    {
        foreach (var activeCase in await cases.GetActiveAsync(identified.PersonId, identified.At, cancellationToken))
        {
            alerts.Report(activeCase, identified);
        }
    }
}
