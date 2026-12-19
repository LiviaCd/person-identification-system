using MediatR;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Persons.Commands.DeletePerson;

public sealed class DeletePersonCommandHandler(
    IPersonRepository personRepository,
    IRecognitionService recognition,
    IAlertOutbox alerts,
    IUnitOfWork unitOfWork) : IRequestHandler<DeletePersonCommand>
{
    public async Task Handle(DeletePersonCommand request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        personRepository.Remove(person);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // The shared database already cascades. With its own database, Recognition needs to be told.
        await recognition.RemovePersonAsync(request.PersonId, cancellationToken);
        alerts.Add(new PersonDeleted(request.PersonId));
    }
}
