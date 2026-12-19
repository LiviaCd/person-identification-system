using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Persistence.Repositories;

public sealed class PersonRepository(AppDbContext dbContext) : IPersonRepository
{
    public Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Persons.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Person>> GetPageAsync(int skip, int take, CancellationToken cancellationToken) =>
        await dbContext.Persons
            .OrderBy(p => p.FullName)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        dbContext.Persons.CountAsync(cancellationToken);

    public void Add(Person person) => dbContext.Persons.Add(person);

    public void Remove(Person person) => dbContext.Persons.Remove(person);
}
