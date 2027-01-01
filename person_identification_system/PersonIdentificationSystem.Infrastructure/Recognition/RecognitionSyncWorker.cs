using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Application.Common.Interfaces;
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
                await DeliverDeletionsAsync(stoppingToken);

                await Task.Delay(IdleDelay, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not update Recognition, trying again: {Error}", ex.Message);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private async Task DeliverDeletionsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IOutboxStore>();
        foreach (var message in await store.PendingAsync(OutboxDestination.Recognition, 50, cancellationToken))
        {
            // A message saved before there were organizations holds only the person.
            var withOrganization = message.Body.Length == 32;
            var organizationId = withOrganization ? new Guid(message.Body.AsSpan(0, 16)) : Organization.DefaultId;
            var personId = new Guid(message.Body.AsSpan(withOrganization ? 16 : 0, 16));

            // One scope for each, because they may belong to different organizations.
            using var owner = scopes.CreateScope();
            owner.ServiceProvider.GetRequiredService<ICurrentOrganization>().Use(organizationId);
            await owner.ServiceProvider.GetRequiredService<HttpRecognitionService>()
                .RemovePersonAsync(personId, cancellationToken);
            await store.RemoveAsync(message.Id, cancellationToken);
        }
    }
}
