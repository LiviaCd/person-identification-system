namespace PersonIdentificationDashboard.Domain.Faces;

public interface IFaceTemplateRepository
{
    /// <summary>All face templates across all persons, for identification matching.</summary>
    Task<IReadOnlyList<FaceTemplate>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<FaceTemplate>> GetByPersonsAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);

    void Add(FaceTemplate template);

    void Remove(FaceTemplate template);
}
