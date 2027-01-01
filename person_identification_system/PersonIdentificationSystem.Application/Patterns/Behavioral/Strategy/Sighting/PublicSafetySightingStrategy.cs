using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;

/// <summary>
/// Sends an alert, but only for a person with an active case: nobody else's name leaves the Dashboard.
/// Unknown faces are ignored.
/// </summary>
public sealed class PublicSafetySightingStrategy(IActiveCaseProvider cases, IAlertOutbox outbox) : ISightingStrategy
{
    public OrganizationMode Mode => OrganizationMode.PublicSafety;

    public async Task HandleAsync(SightingContext context, CancellationToken cancellationToken)
    {
        if (context.PersonId is not { } personId || context.PersonName is null)
        {
            return;
        }

        var active = await cases.GetActiveAsync(personId, context.At, cancellationToken);
        if (active.Count > 0)
        {
            var identified = new PersonIdentified(
                personId, context.PersonName, context.Confidence, context.At, context.Source, context.CameraName);
            outbox.Add(new AlertSighting(identified, active));
        }
    }
}
