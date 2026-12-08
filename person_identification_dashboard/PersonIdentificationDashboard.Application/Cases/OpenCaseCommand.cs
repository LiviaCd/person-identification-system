using MediatR;
using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Application.Cases;

public sealed record OpenCaseCommand(
    Guid PersonId,
    CaseType Type,
    string Institution,
    string? ReferenceNumber,
    string? Description,
    string? LastSeenLocation,
    DateTimeOffset? LastSeenAtUtc,
    DateTimeOffset? ValidUntilUtc) : IRequest<Guid>;
