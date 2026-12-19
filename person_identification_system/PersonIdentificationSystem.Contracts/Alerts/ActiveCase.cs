using PersonIdentificationSystem.Domain.Cases;

namespace PersonIdentificationSystem.Contracts.Alerts;

public sealed record ActiveCase(Guid CaseId, CaseType Type, string? ReferenceNumber);
