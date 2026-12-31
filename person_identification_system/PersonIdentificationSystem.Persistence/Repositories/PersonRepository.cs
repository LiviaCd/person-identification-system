using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Persistence.Repositories;

public sealed class PersonRepository(AppDbContext dbContext) : IPersonRepository
{
    public Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Persons.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Person>> GetPageAsync(
        int skip,
        int take,
        string? search,
        CancellationToken cancellationToken) =>
        await Matching(search)
            .OrderBy(p => p.FullName)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(string? search, CancellationToken cancellationToken) =>
        Matching(search).CountAsync(cancellationToken);

    public void Add(Person person) => dbContext.Persons.Add(person);

    public void Remove(Person person) => dbContext.Persons.Remove(person);

    private IQueryable<Person> Matching(string? search)
    {
        var term = search?.Trim().ToLower();
        return string.IsNullOrEmpty(term)
            ? dbContext.Persons
            : dbContext.Persons.Where(p =>
                p.FullName.ToLower().Contains(term)
                || (p.ExternalReference != null && p.ExternalReference.ToLower().Contains(term)));
    }
}
