using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Vision.Sessions;

namespace PersonIdentificationSystem.Vision.Cameras;

/// <summary>
/// Applies what the Dashboard says about cameras. A live session opened from a camera that was
/// removed, or whose source changed, is stopped: it would keep watching something that is no longer
/// the camera.
/// </summary>
public sealed class CameraSynchronizer(ICameraRegistry registry, ILiveIdentificationSessionManager sessions)
{
    public void Apply(CameraRegistration camera)
    {
        var previous = registry.Set(camera);
        if (previous is not null && NeedsRestart(previous, camera))
        {
            sessions.StopSessionsOfCamera(camera.Id);
        }
    }

    /// <summary>A new source, or a camera no longer watched all the time, ends the sessions that exist.</summary>
    private static bool NeedsRestart(CameraRegistration before, CameraRegistration after) =>
        before.Source != after.Source || (before.Monitored && !after.Monitored);

    public void Remove(Guid cameraId)
    {
        registry.Remove(cameraId);
        sessions.StopSessionsOfCamera(cameraId);
    }

    public void ReplaceAll(IReadOnlyList<CameraRegistration> cameras)
    {
        var previous = registry.Replace(cameras);
        var current = cameras.ToDictionary(c => c.Id);

        foreach (var old in previous)
        {
            if (!current.TryGetValue(old.Id, out var now) || NeedsRestart(old, now))
            {
                sessions.StopSessionsOfCamera(old.Id);
            }
        }
    }
}
