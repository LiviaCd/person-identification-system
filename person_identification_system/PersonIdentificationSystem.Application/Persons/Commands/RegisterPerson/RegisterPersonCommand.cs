using MediatR;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Persons.Commands.RegisterPerson;

public sealed record RegisterPersonCommand(string FullName, string? ExternalReference,
    DateOnly? DateOfBirth = null,
    Gender? Gender = null) : IRequest<Guid>;
