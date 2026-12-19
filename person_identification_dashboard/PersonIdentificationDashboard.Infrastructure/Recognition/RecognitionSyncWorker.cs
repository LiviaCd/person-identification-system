using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PersonIdentificationDashboard.Contracts.Messaging;
using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Infrastructure.Recognition;

/// <summary>
/// Brings Recognition up to date: first copies the templates still in the old table, then delivers
/// the saved deletions. Both are retried until they succeed.
/// </summary>
public sealed class RecognitionSyncWorker(
    IServiceScopeFactory scopes,
    IOptions<RecognitionApiOptions> options,
    ILogger<RecognitionSyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);
    private const int ImportBatch = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.Url))
        {
            logger.LogWarning("Recognition:Url is not set: nobody can be enrolled or recognized");
            return;
        }

        var imported = false;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = scopes.CreateScope())
                {
                    var recognition = scope.ServiceProvider.GetRequiredService<HttpRecognitionService>();
                    if (!imported)
                    {
                        await ImportAsync(scope.ServiceProvider, recognition, stoppingToken);
                        imported = true;
                    }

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

    private async Task ImportAsync(IServiceProvider services, HttpRecognitionService recognition, CancellationToken cancellationToken)
    {
        var templates = await services.GetRequiredService<ILegacyTemplateSource>().ReadAsync(cancellationToken);
        foreach (var batch in templates.Chunk(ImportBatch))
        {
            await recognition.ImportAsync(batch, cancellationToken);
        }

        if (templates.Count > 0)
        {
            logger.LogInformation("Recognition has the {Count} template(s) from the old table", templates.Count);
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
