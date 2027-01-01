using Microsoft.Extensions.Logging;
using PersonIdentificationSystem.Vision.Sessions;

namespace PersonIdentificationSystem.Vision.Cameras;

/// <summary>
/// Keeps a live session running for every camera that is monitored: starts one when there is none,
/// and again after it ended (the stream dropped, the camera restarted). A camera that cannot be
/// opened is tried again after <see cref="RetryAfter"/>.
/// </summary>
public sealed class MonitoredCameraStarter(
    ICameraRegistry registry,
    ILiveIdentificationSessionManager sessions,
    ILogger<MonitoredCameraStarter> logger)
{
    public static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(30);

    private readonly Dictionary<Guid, DateTimeOffset> _retryAt = [];

    public async Task EnsureSessionsAsync(DateTimeOffset now)
    {
        var monitored = registry.All().Where(c => c.Monitored).ToList();

        // Forget cameras that are gone or no longer monitored.
        foreach (var id in _retryAt.Keys.Except(monitored.Select(c => c.Id)).ToList())
        {
            _retryAt.Remove(id);
        }

        foreach (var camera in monitored)
        {
            if (sessions.FindRunningSession(camera.Id) is not null)
            {
                _retryAt.Remove(camera.Id);
                continue;
            }

            if (_retryAt.TryGetValue(camera.Id, out var due) && now < due)
            {
                continue;
            }

            try
            {
                // Opening a source can block for seconds, so it does not run on this loop's thread.
                await Task.Run(() =>
                {
                    sessions.StopSessionsOfCamera(camera.Id); // clears a session that has ended
                    sessions.StartSession(camera.Source, camera.Id, camera.Name, camera.OrganizationId);
                });
                _retryAt.Remove(camera.Id);
                logger.LogInformation("Watching camera {CameraId} ({Name})", camera.Id, camera.Name);
            }
            catch (VideoSourceNotAvailableException)
            {
                // The message of the exception holds the source, which may hold a password.
                _retryAt[camera.Id] = now + RetryAfter;
                logger.LogWarning("Could not open camera {CameraId} ({Name}), trying again later", camera.Id, camera.Name);
            }
        }
    }
}
