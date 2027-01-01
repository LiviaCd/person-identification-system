using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Infrastructure.Video;

/// <summary>
/// Sends Vision the full list of cameras when the Dashboard starts and then every minute. Vision keeps
/// the list only in memory, so this also brings it up to date after it restarts or after a single
/// notification was lost.
/// </summary>
public sealed class CameraSyncWorker(
    IServiceScopeFactory scopes,
    IOptions<VisionOptions> options,
    ILogger<CameraSyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan SyncedDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.Url))
        {
            logger.LogWarning("Vision:Url is not set: Vision will not learn about cameras");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = SyncedDelay;
            try
            {
                using var scope = scopes.CreateScope();
                var cameras = await scope.ServiceProvider.GetRequiredService<ICameraRepository>().GetAllOfAllOrganizationsAsync(stoppingToken);
                await scope.ServiceProvider.GetRequiredService<IVisionCameraClient>()
                    .ReplaceAllAsync(cameras.Select(CameraRegistrations.From).ToList(), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not update the cameras of Vision, trying again: {Error}", ex.Message);
                delay = RetryDelay;
            }

            await Task.Delay(delay, stoppingToken);
        }
    }
}
