using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Domain.Faces;

namespace PersonIdentificationDashboard.Persistence.Repositories;

public sealed class FaceTemplateRepository(AppDbContext dbContext) : IFaceTemplateRepository
{
    public async Task<IReadOnlyList<FaceTemplate>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.FaceTemplates.ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FaceTemplate>> GetByPersonsAsync(
        IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        await dbContext.FaceTemplates.Where(f => personIds.Contains(f.PersonId)).ToListAsync(cancellationToken);

    public void Add(FaceTemplate template) => dbContext.FaceTemplates.Add(template);

    public void Remove(FaceTemplate template) => dbContext.FaceTemplates.Remove(template);
}
