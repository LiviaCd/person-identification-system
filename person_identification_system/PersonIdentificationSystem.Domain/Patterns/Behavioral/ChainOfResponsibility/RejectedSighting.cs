using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility;

/// <summary>A sighting a handler dropped, with the reason, so the trace can be audited.</summary>
public sealed record RejectedSighting(Sighting Sighting, string Reason, string Handler);
