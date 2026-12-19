using MediatR;
using PersonIdentificationSystem.Application.Common.Models;

namespace PersonIdentificationSystem.Application.Identification.Queries.GetIdentificationHistory;

public sealed record GetIdentificationHistoryQuery(int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<IdentificationAttemptDto>>;
