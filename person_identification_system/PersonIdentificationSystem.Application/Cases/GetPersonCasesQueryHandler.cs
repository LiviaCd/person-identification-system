using MediatR;
using PersonIdentificationSystem.Domain.Cases;

namespace PersonIdentificationSystem.Application.Cases;

public sealed class GetPersonCasesQueryHandler(ICaseFileRepository cases)
    : IRequestHandler<GetPersonCasesQuery, IReadOnlyList<CaseFile>>
{
    public Task<IReadOnlyList<CaseFile>> Handle(GetPersonCasesQuery request, CancellationToken cancellationToken) =>
        cases.GetByPersonAsync(request.PersonId, cancellationToken);
}
