namespace PersonIdentificationSystem.Domain.Users;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<User?> GetByUserNameAsync(string userName, CancellationToken cancellationToken);

    /// <summary>The accounts of one organization.</summary>
    Task<IReadOnlyList<User>> GetAllAsync(Guid organizationId, CancellationToken cancellationToken);

    Task<bool> AnyWithRoleAsync(UserRole role, CancellationToken cancellationToken);

    Task<bool> AnyAsync(CancellationToken cancellationToken);

    void Add(User user);
}
