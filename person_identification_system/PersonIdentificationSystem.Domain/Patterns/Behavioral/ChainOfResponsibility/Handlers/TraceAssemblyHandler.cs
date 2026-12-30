using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Handlers;

/// <summary>Last link: builds the <see cref="Trace"/> from the sessions.</summary>
public sealed class TraceAssemblyHandler : ITraceHandler
{
    public Task HandleAsync(TraceContext context, TraceHandlerDelegate next, CancellationToken cancellationToken)
    {
        context.Result = new Trace(context.PersonId, context.Sessions);
        return next(context, cancellationToken);
    }
}
