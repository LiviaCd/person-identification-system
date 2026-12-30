namespace PersonIdentificationSystem.Vision.Cameras;

/// <summary>Runs <see cref="MonitoredCameraStarter"/> every few seconds.</summary>
public sealed class CameraMonitor(MonitoredCameraStarter starter, TimeProvider clock, ILogger<CameraMonitor> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await starter.EnsureSessionsAsync(clock.GetUtcNow());
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not keep the monitored cameras running");
            }

            await Task.Delay(Interval, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}
