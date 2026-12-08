namespace PersonIdentificationDashboard.Domain.Cases;

public interface ICaseFileRepository
{
    Task<IReadOnlyList<CaseFile>> GetByPersonAsync(Guid personId, CancellationToken cancellationToken);

    void Add(CaseFile caseFile);
}
