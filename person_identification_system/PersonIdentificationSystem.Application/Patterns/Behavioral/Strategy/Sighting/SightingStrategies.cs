using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;

/// <summary>Picks the strategy of an organization's mode.</summary>
public sealed class SightingStrategies(IEnumerable<ISightingStrategy> strategies)
{
    private readonly Dictionary<OrganizationMode, ISightingStrategy> _strategies = strategies.ToDictionary(s => s.Mode);

    public ISightingStrategy For(OrganizationMode mode) =>
        _strategies.TryGetValue(mode, out var strategy)
            ? strategy
            : throw new ArgumentOutOfRangeException(nameof(mode), mode, null);
}
