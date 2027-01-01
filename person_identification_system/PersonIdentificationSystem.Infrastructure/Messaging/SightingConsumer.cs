using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Application.Common.Interfaces;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using PersonIdentificationSystem.Application.Identification.Commands.RecordSighting;
using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Infrastructure.Messaging;

/// <summary>
/// Puts the sightings Vision sends into the history, one at a time. A message is removed only once
/// it is saved; one that cannot be read goes to the dead letter queue.
/// </summary>
public sealed class SightingConsumer(
    IServiceScopeFactory scopes,
    IOptions<RabbitMqOptions> options,
    ILogger<SightingConsumer> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            return; // the publisher already warns about this
        }

        var factory = new ConnectionFactory
        {
            HostName = settings.Host,
            Port = settings.Port,
            UserName = settings.UserName,
            Password = settings.Password,
        };

        // The first connection is retried here; later drops are recovered by the client.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await ConsumeAsync(channel, stoppingToken);
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not reach RabbitMQ, trying again: {Error}", ex.Message);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(IChannel channel, CancellationToken stoppingToken)
    {
        await channel.QueueDeclareAsync(
            SightingQueue.DeadLetterName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            SightingQueue.Name, durable: true, exclusive: false, autoDelete: false, SightingQueue.Arguments(),
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, 1, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var sighting = JsonSerializer.Deserialize<SightingRecorded>(delivery.Body.Span)
                    ?? throw new JsonException("Empty sighting.");
                using (var scope = scopes.CreateScope())
                {
                    // The camera says whose sighting it is; the message only when there is no camera.
                    var owner = sighting.CameraId is { } cameraId
                        ? await scope.ServiceProvider.GetRequiredService<ICameraRepository>()
                            .FindOrganizationAsync(cameraId, stoppingToken)
                        : null;
                    var organizationId = owner ?? sighting.OrganizationId;
                    if (organizationId != Guid.Empty)
                    {
                        scope.ServiceProvider.GetRequiredService<ICurrentOrganization>().Use(organizationId);
                        await scope.ServiceProvider.GetRequiredService<ISender>()
                            .Send(new RecordSightingCommand(sighting), stoppingToken);
                    }
                    else
                    {
                        logger.LogWarning("A sighting of no known organization was dropped");
                    }
                }

                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Unreadable message moved to {Queue}", SightingQueue.DeadLetterName);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not save a sighting, it will be delivered again");
                await Task.Delay(RetryDelay, stoppingToken);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(SightingQueue.Name, autoAck: false, consumer, stoppingToken);
    }
}
