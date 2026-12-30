namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility;

/// <summary>A built chain of handlers, ready to run.</summary>
public sealed class TracePipeline
{
    private readonly TraceHandlerDelegate _chain;

    internal TracePipeline(TraceHandlerDelegate chain) => _chain = chain;

    public async Task<TraceContext> RunAsync(TraceContext context, CancellationToken cancellationToken = default)
    {
        await _chain(context, cancellationToken);
        return context;
    }
}
