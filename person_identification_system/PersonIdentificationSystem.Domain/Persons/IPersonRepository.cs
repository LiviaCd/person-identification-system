namespace PersonIdentificationSystem.Domain.Persons;

public interface IPersonRepository
{
    Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>A page of persons ordered by name; <paramref name="search"/> keeps only persons whose name or external reference contains it, ignoring case.</summary>
    Task<IReadOnlyList<Person>> GetPageAsync(int skip, int take, string? search, CancellationToken cancellationToken);

    Task<int> CountAsync(string? search, CancellationToken cancellationToken);

    void Add(Person person);

    void Remove(Person person);
}
