using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;

/// <summary>Strategy: what an organization of one mode does when someone is seen.</summary>
public interface ISightingStrategy
{
    OrganizationMode Mode { get; }

    /// <summary>Only stages changes: the caller saves them together with the history row.</summary>
    Task HandleAsync(SightingContext context, CancellationToken cancellationToken);
}
