using MediatR;
using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Application.Cases;

public sealed record GetPersonCasesQuery(Guid PersonId) : IRequest<IReadOnlyList<CaseFile>>;

public sealed class GetPersonCasesQueryHandler(ICaseFileRepository cases)
    : IRequestHandler<GetPersonCasesQuery, IReadOnlyList<CaseFile>>
{
    public Task<IReadOnlyList<CaseFile>> Handle(GetPersonCasesQuery request, CancellationToken cancellationToken) =>
        cases.GetByPersonAsync(request.PersonId, cancellationToken);
}
