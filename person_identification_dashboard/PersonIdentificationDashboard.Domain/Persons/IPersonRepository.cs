using PersonIdentificationDashboard.Domain.Faces;

namespace PersonIdentificationDashboard.Domain.Persons;

public interface IPersonRepository
{
    Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Person?> GetByIdWithFaceTemplatesAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Person>> GetPageAsync(int skip, int take, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>All face templates across all persons, for identification matching.</summary>
    Task<IReadOnlyList<FaceTemplate>> GetAllFaceTemplatesAsync(CancellationToken cancellationToken);

    void Add(Person person);

    void Remove(Person person);

    /// <summary>
    /// Stages a face template just enrolled onto an already-tracked <see cref="Person"/> as a
    /// new row. This is needed because the template's id is a client-generated, non-default
    /// Guid: persistence change-tracking that only watches for mutations on an already-loaded
    /// aggregate cannot tell that key apart from an existing row's, so it must be told
    /// explicitly that this particular template is new.
    /// </summary>
    void AddFaceTemplate(FaceTemplate faceTemplate);
}
