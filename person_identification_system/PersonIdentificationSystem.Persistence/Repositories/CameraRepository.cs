using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Persistence.Repositories;

public sealed class CameraRepository(AppDbContext dbContext) : ICameraRepository
{
    public Task<Camera?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Cameras.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Camera>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Cameras.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken)
    {
        var lower = name.Trim().ToLower();
        return dbContext.Cameras.AnyAsync(c => c.Name.ToLower() == lower && c.Id != exceptId, cancellationToken);
    }

    public async Task<IReadOnlyList<Camera>> GetAllOfAllOrganizationsAsync(CancellationToken cancellationToken) =>
        await dbContext.Cameras.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);

    public Task<Guid?> FindOrganizationAsync(Guid cameraId, CancellationToken cancellationToken) =>
        dbContext.Cameras.IgnoreQueryFilters()
            .Where(c => c.Id == cameraId)
            .Select(c => (Guid?)c.OrganizationId)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(Camera camera) => dbContext.Cameras.Add(camera);

    public void Remove(Camera camera) => dbContext.Cameras.Remove(camera);
}
