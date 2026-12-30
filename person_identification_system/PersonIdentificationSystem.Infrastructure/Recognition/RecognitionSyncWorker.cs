using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PersonIdentificationSystem.Contracts.Messaging;
using PersonIdentificationSystem.Contracts.Recognition;

namespace PersonIdentificationSystem.Infrastructure.Recognition;

/// <summary>
/// Brings Recognition up to date by delivering the saved deletions. They are retried until they succeed.
/// </summary>
public sealed class RecognitionSyncWorker(
    IServiceScopeFactory scopes,
    IOptions<RecognitionApiOptions> options,
    ILogger<RecognitionSyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.Url))
        {
            logger.LogWarning("Recognition:Url is not set: nobody can be enrolled or recognized");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = scopes.CreateScope())
                {
                    var recognition = scope.ServiceProvider.GetRequiredService<HttpRecognitionService>();
                    await DeliverDeletionsAsync(scope.ServiceProvider, recognition, stoppingToken);
                }

                await Task.Delay(IdleDelay, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not update Recognition, trying again: {Error}", ex.Message);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private static async Task DeliverDeletionsAsync(
        IServiceProvider services, HttpRecognitionService recognition, CancellationToken cancellationToken)
    {
        var store = services.GetRequiredService<IOutboxStore>();
        foreach (var message in await store.PendingAsync(OutboxDestination.Recognition, 50, cancellationToken))
        {
            await recognition.RemovePersonAsync(new Guid(message.Body), cancellationToken);
            await store.RemoveAsync(message.Id, cancellationToken);
        }
    }
}
