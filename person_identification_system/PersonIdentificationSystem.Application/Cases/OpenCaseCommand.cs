using MediatR;
using PersonIdentificationSystem.Domain.Cases;

namespace PersonIdentificationSystem.Application.Cases;

public sealed record OpenCaseCommand(
    Guid PersonId,
    CaseType Type,
    string Institution,
    string? ReferenceNumber,
    string? Description,
    string? LastSeenLocation,
    DateTimeOffset? LastSeenAtUtc,
    DateTimeOffset? ValidUntilUtc) : IRequest<Guid>;
