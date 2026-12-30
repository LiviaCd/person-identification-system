using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Handlers;

/// <summary>Collapses repeats from the same camera within a short window, keeping the most confident one.</summary>
public sealed class DeduplicationHandler(TimeSpan window) : ITraceHandler
{
    public Task HandleAsync(TraceContext context, TraceHandlerDelegate next, CancellationToken cancellationToken)
    {
        var result = new List<Sighting>();
        foreach (var sighting in context.Sightings.OrderBy(s => s.At))
        {
            var last = result.Count > 0 ? result[^1] : null;
            if (last is null || last.Camera != sighting.Camera || sighting.At - last.At >= window)
            {
                result.Add(sighting);
                continue;
            }

            if (sighting.Confidence > last.Confidence)
            {
                result[^1] = sighting;
                context.Rejected.Add(new(last, "duplicate", nameof(DeduplicationHandler)));
            }
            else
            {
                context.Rejected.Add(new(sighting, "duplicate", nameof(DeduplicationHandler)));
            }
        }

        context.Sightings = result;
        return next(context, cancellationToken);
    }
}
