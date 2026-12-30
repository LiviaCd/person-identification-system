using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility;

/// <summary>The state that travels down the chain. Create a new one for every run.</summary>
public sealed class TraceContext
{
    public TraceContext(Guid personId, IEnumerable<Sighting> sightings)
    {
        PersonId = personId;
        Sightings = sightings.ToList();
    }

    public Guid PersonId { get; }

    public IReadOnlyList<Sighting> Sightings { get; set; }

    public List<RejectedSighting> Rejected { get; } = [];

    public IReadOnlyList<IReadOnlyList<Sighting>> Sessions { get; set; } = [];

    public Trace? Result { get; set; }
}
