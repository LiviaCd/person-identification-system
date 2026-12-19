using MediatR;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Cases;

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
