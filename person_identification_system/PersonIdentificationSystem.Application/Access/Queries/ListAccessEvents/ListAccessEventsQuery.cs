using MediatR;
using PersonIdentificationSystem.Application.Common.Models;

namespace PersonIdentificationSystem.Application.Access.Queries.ListAccessEvents;

public sealed record ListAccessEventsQuery(int Page = 1, int PageSize = 25) : IRequest<PagedResult<AccessEventDto>>;
