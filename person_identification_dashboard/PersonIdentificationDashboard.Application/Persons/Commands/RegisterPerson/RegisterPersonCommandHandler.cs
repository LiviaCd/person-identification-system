using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Persons.Commands.RegisterPerson;

public sealed class RegisterPersonCommandHandler(
    IPersonRepository personRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RegisterPersonCommand, Guid>
{
    public async Task<Guid> Handle(RegisterPersonCommand request, CancellationToken cancellationToken)
    {
        var person = Person.Register(request.FullName, request.ExternalReference, dateTimeProvider.UtcNow);

        personRepository.Add(person);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return person.Id;
    }
}
