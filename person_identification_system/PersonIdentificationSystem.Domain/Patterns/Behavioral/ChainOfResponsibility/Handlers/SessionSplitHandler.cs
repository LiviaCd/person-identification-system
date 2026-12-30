using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Handlers;

/// <summary>Starts a new session whenever the gap between two sightings is longer than the limit.</summary>
public sealed class SessionSplitHandler(TimeSpan maximumGap) : ITraceHandler
{
    public Task HandleAsync(TraceContext context, TraceHandlerDelegate next, CancellationToken cancellationToken)
    {
        var sessions = new List<IReadOnlyList<Sighting>>();
        var current = new List<Sighting>();

        foreach (var sighting in context.Sightings)
        {
            if (current.Count > 0 && sighting.At - current[^1].At > maximumGap)
            {
                sessions.Add(current);
                current = [];
            }

            current.Add(sighting);
        }

        if (current.Count > 0)
            sessions.Add(current);

        context.Sessions = sessions;
        return next(context, cancellationToken);
    }
}
