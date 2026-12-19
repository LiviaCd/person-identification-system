using MediatR;

namespace PersonIdentificationSystem.Application.Persons.Commands.DeletePerson;

public sealed record DeletePersonCommand(Guid PersonId) : IRequest;
