using MediatR;
using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Application.Cases;

public sealed record GetPersonCasesQuery(Guid PersonId) : IRequest<IReadOnlyList<CaseFile>>;
