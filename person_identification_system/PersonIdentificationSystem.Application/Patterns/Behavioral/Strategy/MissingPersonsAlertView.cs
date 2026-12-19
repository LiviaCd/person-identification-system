using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy;

/// <summary>Missing persons organizations: only missing persons, without access to their files.</summary>
public sealed class MissingPersonsAlertView : IAlertViewStrategy
{
    public bool Handles(UserRole role) => role == UserRole.MissingPersonsOrganization;

    public IReadOnlyList<AlertViewDto> Apply(IReadOnlyList<CaseAlert> alerts) =>
        alerts
            .Where(a => a.Type == CaseType.Missing)
            .Select(a => new AlertViewDto(
                a.Type, a.ReferenceNumber, null, a.FullName, a.Confidence, a.Source, a.LastSeenAt, a.Sightings, a.Camera))
            .ToList();
}
