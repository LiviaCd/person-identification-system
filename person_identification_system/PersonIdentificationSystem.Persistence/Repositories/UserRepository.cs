using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Persistence.Repositories;

public sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken)
    {
        var normalized = User.Normalize(userName);
        return dbContext.Users.FirstOrDefaultAsync(u => u.UserName == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(Guid organizationId, CancellationToken cancellationToken) =>
        await dbContext.Users
            .Where(u => u.OrganizationId == organizationId)
            .OrderBy(u => u.UserName)
            .ToListAsync(cancellationToken);

    public Task<bool> AnyWithRoleAsync(UserRole role, CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(u => u.Role == role, cancellationToken);

    public Task<bool> AnyAsync(CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(cancellationToken);

    public void Add(User user) => dbContext.Users.Add(user);
}
