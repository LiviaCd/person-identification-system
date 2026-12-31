using MediatR;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Persons.Commands.RegisterPerson;

public sealed class RegisterPersonCommandHandler(
    IPersonRepository personRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RegisterPersonCommand, Guid>
{
    public async Task<Guid> Handle(RegisterPersonCommand request, CancellationToken cancellationToken)
    {
        var person = Person.Register(request.FullName, request.ExternalReference, dateTimeProvider.UtcNow);

        person.ChangeDemographics(request.DateOfBirth, request.Gender);

        personRepository.Add(person);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return person.Id;
    }
}
