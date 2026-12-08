using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;
using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Strategy;

/// <summary>Police and administrators: every alert with every detail.</summary>
public sealed class FullAccessAlertView : IAlertViewStrategy
{
    public bool Handles(UserRole role) => role is UserRole.Police or UserRole.Administrator;

    public IReadOnlyList<AlertViewDto> Apply(IReadOnlyList<CaseAlert> alerts) =>
        alerts
            .Select(a => new AlertViewDto(
                a.Type, a.ReferenceNumber, a.PersonId, a.FullName, a.Confidence, a.Source, a.LastSeenAt, a.Sightings))
            .ToList();
}
