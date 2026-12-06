using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Persistence.Repositories;

public sealed class PersonRepository(AppDbContext dbContext) : IPersonRepository
{
    public Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Persons.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Person?> GetByIdWithFaceTemplatesAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Persons
            .Include(p => p.FaceTemplates)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Person>> GetPageAsync(int skip, int take, CancellationToken cancellationToken) =>
        await dbContext.Persons
            .Include(p => p.FaceTemplates)
            .OrderBy(p => p.FullName)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        dbContext.Persons.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<FaceTemplate>> GetAllFaceTemplatesAsync(CancellationToken cancellationToken) =>
        await dbContext.FaceTemplates.ToListAsync(cancellationToken);

    public void Add(Person person) => dbContext.Persons.Add(person);

    public void Remove(Person person) => dbContext.Persons.Remove(person);

    public void AddFaceTemplate(FaceTemplate faceTemplate) => dbContext.FaceTemplates.Add(faceTemplate);
}
