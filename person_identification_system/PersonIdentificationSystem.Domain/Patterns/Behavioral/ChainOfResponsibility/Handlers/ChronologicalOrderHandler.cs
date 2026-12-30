namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Handlers;

/// <summary>Sorts sightings by time. Later handlers rely on this order.</summary>
public sealed class ChronologicalOrderHandler : ITraceHandler
{
    public Task HandleAsync(TraceContext context, TraceHandlerDelegate next, CancellationToken cancellationToken)
    {
        context.Sightings = context.Sightings.OrderBy(s => s.At).ToList();
        return next(context, cancellationToken);
    }
}
