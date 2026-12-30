using MediatR;
using PersonIdentificationSystem.Application.Common.Models;

namespace PersonIdentificationSystem.Application.Persons.Queries.ListPersons;

public sealed record ListPersonsQuery(int Page = 1, int PageSize = 20, string? Search = null) : IRequest<PagedResult<PersonDto>>;
