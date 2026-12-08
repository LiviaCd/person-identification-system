using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;
using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Strategy;

/// <summary>Strategy: decides which alerts, and which of their details, a role receives.</summary>
public interface IAlertViewStrategy
{
    bool Handles(UserRole role);

    IReadOnlyList<AlertViewDto> Apply(IReadOnlyList<CaseAlert> alerts);
}
