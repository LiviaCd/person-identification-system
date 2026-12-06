using MediatR;

namespace PersonIdentificationDashboard.Application.Persons.Queries.GetPersonById;

public sealed record GetPersonByIdQuery(Guid PersonId) : IRequest<PersonDto>;
