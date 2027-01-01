namespace PersonIdentificationSystem.Vision.Clients;

public interface IPersonDirectory
{
    /// <summary>Null when the Dashboard has no such person.</summary>
    Task<string?> GetNameAsync(Guid personId, Guid organizationId, CancellationToken cancellationToken);
}
