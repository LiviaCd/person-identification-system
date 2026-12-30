namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility;

/// <summary>
/// Chain of Responsibility: one step in building a trace. A handler does its part, then either calls
/// <paramref name="next"/> to continue or returns without calling it to stop the chain.
/// </summary>
public interface ITraceHandler
{
    Task HandleAsync(TraceContext context, TraceHandlerDelegate next, CancellationToken cancellationToken);
}
