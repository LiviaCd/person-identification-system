namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Handlers;

/// <summary>Drops weak matches. Stops the chain when nothing is left.</summary>
public sealed class ConfidenceFilterHandler(double minimumConfidence) : ITraceHandler
{
    public Task HandleAsync(TraceContext context, TraceHandlerDelegate next, CancellationToken cancellationToken)
    {
        var kept = new List<PersonIdentificationSystem.Domain.Tracing.Sighting>();
        foreach (var sighting in context.Sightings)
        {
            if (sighting.Confidence >= minimumConfidence)
                kept.Add(sighting);
            else
                context.Rejected.Add(new(sighting, $"confidence below {minimumConfidence}", nameof(ConfidenceFilterHandler)));
        }

        context.Sightings = kept;
        return kept.Count == 0 ? Task.CompletedTask : next(context, cancellationToken);
    }
}
