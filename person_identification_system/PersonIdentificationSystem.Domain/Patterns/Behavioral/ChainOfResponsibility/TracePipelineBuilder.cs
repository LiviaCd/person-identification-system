namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility;

/// <summary>Links handlers in the order they are added.</summary>
public sealed class TracePipelineBuilder
{
    private readonly List<ITraceHandler> _handlers = [];

    public TracePipelineBuilder Use(ITraceHandler handler)
    {
        _handlers.Add(handler);
        return this;
    }

    public TracePipeline Build()
    {
        TraceHandlerDelegate chain = (_, _) => Task.CompletedTask;

        for (var i = _handlers.Count - 1; i >= 0; i--)
        {
            var handler = _handlers[i];
            var next = chain;
            chain = (context, token) => handler.HandleAsync(context, next, token);
        }

        return new TracePipeline(chain);
    }
}
