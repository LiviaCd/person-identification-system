namespace PersonIdentificationSystem.Contracts.Vision;

/// <summary>What the Dashboard asks Vision. It signs in with <see cref="DashboardApi.ApiKeyHeader"/>.</summary>
public static class VisionApi
{
    /// <summary>PUT replaces the whole list of cameras.</summary>
    public const string Cameras = "/api/cameras";

    /// <summary>PUT adds or changes one camera; DELETE removes it.</summary>
    public static string Camera(Guid cameraId) => $"/api/cameras/{cameraId}";
}
