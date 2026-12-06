using MediatR;
using PersonIdentificationDashboard.Application.Common.Models;
using PersonIdentificationDashboard.Domain.Identification;

namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationHistory;

public sealed class GetIdentificationHistoryQueryHandler(IIdentificationAttemptRepository attemptRepository)
    : IRequestHandler<GetIdentificationHistoryQuery, PagedResult<IdentificationAttemptDto>>
{
    public async Task<PagedResult<IdentificationAttemptDto>> Handle(
        GetIdentificationHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var skip = (request.Page - 1) * request.PageSize;

        var attempts = await attemptRepository.GetPageAsync(skip, request.PageSize, cancellationToken);
        var totalCount = await attemptRepository.CountAsync(cancellationToken);

        var items = attempts
            .Select(a => new IdentificationAttemptDto(
                a.Id,
                a.MatchedPersonId,
                a.Confidence,
                a.Outcome.ToString(),
                a.AttemptedAtUtc))
            .ToList();

        return new PagedResult<IdentificationAttemptDto>(items, totalCount, request.Page, request.PageSize);
    }
}
