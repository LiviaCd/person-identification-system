using MediatR;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Persons.Commands.UpdatePerson;

public sealed class UpdatePersonCommandHandler(
    IPersonRepository personRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdatePersonCommand>
{
    public async Task Handle(UpdatePersonCommand request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        person.Rename(request.FullName);
        person.ChangeExternalReference(request.ExternalReference);
        person.ChangeDemographics(request.DateOfBirth, request.Gender);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
