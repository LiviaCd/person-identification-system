using MediatR;

namespace PersonIdentificationSystem.Application.Persons.Queries.GetPersonById;

public sealed record GetPersonByIdQuery(Guid PersonId) : IRequest<PersonDto>;
