using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy;

/// <summary>Camera operators: that there was a possible match, and nothing about who or why.</summary>
public sealed class AnonymousAlertView : IAlertViewStrategy
{
    public bool Handles(UserRole role) => role == UserRole.CameraOperator;

    public IReadOnlyList<AlertViewDto> Apply(IReadOnlyList<CaseAlert> alerts) =>
        alerts
            .Select(a => new AlertViewDto(null, null, null, null, null, a.Source, a.LastSeenAt, a.Sightings, a.Camera))
            .ToList();
}
