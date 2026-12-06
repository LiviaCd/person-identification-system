using MediatR;

namespace PersonIdentificationDashboard.Application.Persons.Commands.DeletePerson;

public sealed record DeletePersonCommand(Guid PersonId) : IRequest;
