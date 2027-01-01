using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Faces;

namespace PersonIdentificationSystem.Recognition;

public sealed class FaceTemplateRepository(RecognitionDbContext dbContext) : IFaceTemplateRepository
{
    public async Task<IReadOnlyList<FaceTemplate>> GetAllAsync(Guid organizationId, CancellationToken cancellationToken) =>
        await dbContext.FaceTemplates.Where(f => f.OrganizationId == organizationId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FaceTemplate>> GetByPersonsAsync(
        Guid organizationId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        await dbContext.FaceTemplates.Where(f => f.OrganizationId == organizationId && personIds.Contains(f.PersonId)).ToListAsync(cancellationToken);

    public void Add(FaceTemplate template) => dbContext.FaceTemplates.Add(template);

    public void Remove(FaceTemplate template) => dbContext.FaceTemplates.Remove(template);
}
