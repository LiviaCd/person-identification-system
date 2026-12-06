using MediatR;
using PersonIdentificationDashboard.Application.Common.Models;

namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationHistory;

public sealed record GetIdentificationHistoryQuery(int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<IdentificationAttemptDto>>;
