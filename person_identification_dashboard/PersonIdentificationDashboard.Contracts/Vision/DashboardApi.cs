namespace PersonIdentificationDashboard.Contracts.Vision;

/// <summary>What Vision asks the Dashboard.</summary>
public static class DashboardApi
{
    public const string ApiKeyHeader = "X-Api-Key";

    public static string PersonName(Guid personId) => $"/internal/persons/{personId}/name";
}
