namespace PersonIdentificationDashboard.Domain.Persons;

public interface IPersonRepository
{
    Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Person>> GetPageAsync(int skip, int take, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    void Add(Person person);

    void Remove(Person person);
}
