using MediatR;
using PersonIdentificationSystem.Domain.Cases;

namespace PersonIdentificationSystem.Application.Cases;

public sealed record GetPersonCasesQuery(Guid PersonId) : IRequest<IReadOnlyList<CaseFile>>;
