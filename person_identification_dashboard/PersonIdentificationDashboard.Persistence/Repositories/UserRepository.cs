using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Persistence.Repositories;

public sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken)
    {
        var normalized = User.Normalize(userName);
        return dbContext.Users.FirstOrDefaultAsync(u => u.UserName == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Users.OrderBy(u => u.UserName).ToListAsync(cancellationToken);

    public Task<bool> AnyAsync(CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(cancellationToken);

    public void Add(User user) => dbContext.Users.Add(user);
}
