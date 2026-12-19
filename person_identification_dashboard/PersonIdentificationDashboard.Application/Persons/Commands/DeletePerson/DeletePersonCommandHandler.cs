using MediatR;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Persons.Commands.DeletePerson;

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
