using MediatR;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Persons.Commands.UpdatePerson;

public sealed record UpdatePersonCommand(Guid PersonId, string FullName, string? ExternalReference,
    DateOnly? DateOfBirth = null,
    Gender? Gender = null) : IRequest;
