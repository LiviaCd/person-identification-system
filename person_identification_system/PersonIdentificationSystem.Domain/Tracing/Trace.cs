namespace PersonIdentificationSystem.Domain.Tracing;

/// <summary>Where a person went: one or more sessions, each a time-ordered list of sightings.</summary>
public sealed record Trace(Guid PersonId, IReadOnlyList<IReadOnlyList<Sighting>> Sessions)
{
    public IEnumerable<Sighting> Sightings => Sessions.SelectMany(session => session);
}
