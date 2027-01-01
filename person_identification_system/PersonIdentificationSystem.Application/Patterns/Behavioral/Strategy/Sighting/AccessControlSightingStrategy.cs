using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;

/// <summary>Decides whether the person may be where the camera is and writes it down, unknown faces included.</summary>
public sealed class AccessControlSightingStrategy(
    IZoneRepository zones,
    IAccessGrantRepository grants,
    IAccessEventRepository events,
    AccessOptions options) : ISightingStrategy
{
    public OrganizationMode Mode => OrganizationMode.AccessControl;

    public async Task HandleAsync(SightingContext context, CancellationToken cancellationToken)
    {
        // Without a camera in a zone there is no door to decide about.
        if (context is not { Organization: { } organization, Camera: { ZoneId: { } zoneId } camera })
        {
            return;
        }

        var all = (await zones.GetAllAsync(cancellationToken)).ToDictionary(z => z.Id);
        var chain = new List<Zone>();
        for (Guid? id = zoneId; id is { } current && all.TryGetValue(current, out var zone); id = zone.ParentZoneId)
        {
            chain.Add(zone);
        }

        var refusal = AccessPipeline.Refusal(new AccessContext
        {
            PersonId = context.PersonId,
            FaceHidden = context.FaceHidden,
            Confidence = context.Confidence,
            MinimumConfidence = options.MinimumConfidence,
            LocalTime = organization.LocalTime(context.At),
            ZoneIds = chain.Select(z => z.Id).ToList(),
            Grants = context.PersonId is { } personId
                ? await grants.GetByPersonAsync(personId, cancellationToken)
                : [],
        });

        var accessEvent = AccessEvent.Record(
            context.SightingId, camera.Id, camera.Name, zoneId,
            string.Join(" / ", chain.AsEnumerable().Reverse().Select(z => z.Name)),
            camera.Direction, context.PersonId, context.Confidence, context.At, refusal);

        events.Add(accessEvent, AccessEventImage.For(accessEvent, context.FaceImage));
    }
}
