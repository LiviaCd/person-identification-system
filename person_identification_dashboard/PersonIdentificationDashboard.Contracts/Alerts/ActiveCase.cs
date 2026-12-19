using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Contracts.Alerts;

public sealed record ActiveCase(Guid CaseId, CaseType Type, string? ReferenceNumber);
