namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility;

/// <summary>The rest of the chain, as seen from one handler.</summary>
public delegate Task TraceHandlerDelegate(TraceContext context, CancellationToken cancellationToken);
