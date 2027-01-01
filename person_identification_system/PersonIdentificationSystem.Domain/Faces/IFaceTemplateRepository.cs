namespace PersonIdentificationSystem.Domain.Faces;

public interface IFaceTemplateRepository
{
    /// <summary>All face templates of one organization, for identification matching.</summary>
    Task<IReadOnlyList<FaceTemplate>> GetAllAsync(Guid organizationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FaceTemplate>> GetByPersonsAsync(Guid organizationId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);

    void Add(FaceTemplate template);

    void Remove(FaceTemplate template);
}
