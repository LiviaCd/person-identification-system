namespace PersonIdentificationDashboard.Domain.Common;

/// <summary>Commits the changes made through repositories in a single transaction.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
