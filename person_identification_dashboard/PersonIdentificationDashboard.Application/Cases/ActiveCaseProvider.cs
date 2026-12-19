using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Application.Cases;

public sealed class ActiveCaseProvider(ICaseFileRepository cases) : IActiveCaseProvider
{
    public async Task<IReadOnlyList<ActiveCase>> GetActiveAsync(Guid personId, DateTimeOffset at, CancellationToken cancellationToken) =>
        (await cases.GetByPersonAsync(personId, cancellationToken))
            .Where(c => c.ValidUntilUtc is null || c.ValidUntilUtc > at)
            .Select(c => new ActiveCase(c.Id, c.Type, c.ReferenceNumber))
            .ToList();
}
