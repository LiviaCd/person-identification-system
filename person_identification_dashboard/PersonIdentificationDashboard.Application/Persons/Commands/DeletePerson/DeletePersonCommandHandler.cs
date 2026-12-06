using MediatR;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Persons.Commands.DeletePerson;

public sealed class DeletePersonCommandHandler(
    IPersonRepository personRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<DeletePersonCommand>
{
    public async Task Handle(DeletePersonCommand request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        personRepository.Remove(person);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
