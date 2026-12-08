using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Domain.Cases;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Patterns.Creational.Builder;
using PersonIdentificationDashboard.Domain.Persons;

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

public sealed class OpenCaseCommandHandler(
    IPersonRepository persons,
    ICaseFileRepository cases,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock) : IRequestHandler<OpenCaseCommand, Guid>
{
    public async Task<Guid> Handle(OpenCaseCommand request, CancellationToken cancellationToken)
    {
        if (await persons.GetByIdAsync(request.PersonId, cancellationToken) is null)
        {
            throw new PersonNotFoundException(request.PersonId);
        }

        var builder = request.Type switch
        {
            CaseType.Missing => CaseFileBuilder.ForMissingPerson(request.PersonId, request.Institution),
            CaseType.Wanted => CaseFileBuilder.ForWantedPerson(request.PersonId, request.Institution),
            _ => throw new DomainException("Unknown case type."),
        };

        var caseFile = builder
            .WithReferenceNumber(request.ReferenceNumber)
            .WithDescription(request.Description)
            .LastSeen(request.LastSeenLocation, request.LastSeenAtUtc)
            .ValidUntil(request.ValidUntilUtc)
            .Build(clock.UtcNow);

        cases.Add(caseFile);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return caseFile.Id;
    }
}
