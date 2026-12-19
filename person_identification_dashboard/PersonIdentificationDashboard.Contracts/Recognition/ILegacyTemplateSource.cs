namespace PersonIdentificationDashboard.Contracts.Recognition;

/// <summary>The templates still in the Dashboard's old table.</summary>
public interface ILegacyTemplateSource
{
    Task<IReadOnlyList<ImportedTemplate>> ReadAsync(CancellationToken cancellationToken);
}
