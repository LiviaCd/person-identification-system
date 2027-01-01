using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PersonIdentificationSystem.Application.Access;

namespace PersonIdentificationSystem.Infrastructure.Access;

/// <summary>Runs <see cref="UnknownImageRetention"/> when the Dashboard starts and then every hour.</summary>
public sealed class UnknownImageCleanupWorker(
    IServiceScopeFactory scopes,
    ILogger<UnknownImageCleanupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var removed = await scope.ServiceProvider.GetRequiredService<UnknownImageRetention>()
                    .RemoveExpiredAsync(stoppingToken);
                if (removed > 0)
                {
                    logger.LogInformation("Removed {Count} expired pictures of unknown people", removed);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not remove expired pictures, trying again later: {Error}", ex.Message);
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
