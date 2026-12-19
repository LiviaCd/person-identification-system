using MediatR;

namespace PersonIdentificationSystem.Application.Persons.Commands.RegisterPerson;

public sealed record RegisterPersonCommand(string FullName, string? ExternalReference) : IRequest<Guid>;
