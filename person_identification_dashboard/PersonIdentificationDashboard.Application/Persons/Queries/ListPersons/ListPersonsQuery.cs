using MediatR;
using PersonIdentificationDashboard.Application.Common.Models;

namespace PersonIdentificationDashboard.Application.Persons.Queries.ListPersons;

public sealed record ListPersonsQuery(int Page = 1, int PageSize = 20) : IRequest<PagedResult<PersonDto>>;
