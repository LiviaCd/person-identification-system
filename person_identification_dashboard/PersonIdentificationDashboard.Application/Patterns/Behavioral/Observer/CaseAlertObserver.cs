using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

/// <summary>Raises an alert for each case of the recognized person that has not expired.</summary>
public sealed class CaseAlertObserver(ICaseFileRepository cases, AlertStore alerts) : IIdentificationObserver
{
    public async Task OnPersonIdentifiedAsync(PersonIdentified identified, CancellationToken cancellationToken)
    {
        foreach (var caseFile in await cases.GetByPersonAsync(identified.PersonId, cancellationToken))
        {
            if (caseFile.ValidUntilUtc is null || caseFile.ValidUntilUtc > identified.At)
            {
                alerts.Report(caseFile, identified);
            }
        }
    }
}
