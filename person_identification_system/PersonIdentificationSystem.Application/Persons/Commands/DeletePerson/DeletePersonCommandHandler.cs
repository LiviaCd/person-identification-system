using MediatR;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Persons.Commands.DeletePerson;

public sealed class DeletePersonCommandHandler(
    IPersonRepository personRepository,
    IRecognitionOutbox recognition,
    IAlertOutbox alerts,
    IUnitOfWork unitOfWork) : IRequestHandler<DeletePersonCommand>
{
    public async Task Handle(DeletePersonCommand request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        personRepository.Remove(person);
        alerts.Add(new PersonDeleted(request.PersonId));
        recognition.RemovePerson(request.PersonId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

    }
}
