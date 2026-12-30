using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Handlers;

/// <summary>Drops a sighting when the person could not have travelled from the previous camera in time.</summary>
public sealed class PlausibilityHandler(ICameraTravelTimes travelTimes) : ITraceHandler
{
    public Task HandleAsync(TraceContext context, TraceHandlerDelegate next, CancellationToken cancellationToken)
    {
        var accepted = new List<Sighting>();
        foreach (var sighting in context.Sightings)
        {
            if (accepted.Count > 0)
            {
                var previous = accepted[^1];
                if (sighting.At - previous.At < travelTimes.MinimumBetween(previous.Camera, sighting.Camera))
                {
                    context.Rejected.Add(new(
                        sighting,
                        $"impossible jump {previous.Camera} -> {sighting.Camera}",
                        nameof(PlausibilityHandler)));
                    continue;
                }
            }

            accepted.Add(sighting);
        }

        context.Sightings = accepted;
        return next(context, cancellationToken);
    }
}
