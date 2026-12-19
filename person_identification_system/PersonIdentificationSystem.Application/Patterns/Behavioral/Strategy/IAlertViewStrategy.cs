using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy;

/// <summary>Strategy: decides which alerts, and which of their details, a role receives.</summary>
public interface IAlertViewStrategy
{
    bool Handles(UserRole role);

    IReadOnlyList<AlertViewDto> Apply(IReadOnlyList<CaseAlert> alerts);
}
