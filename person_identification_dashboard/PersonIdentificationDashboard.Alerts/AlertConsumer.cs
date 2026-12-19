using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using PersonIdentificationDashboard.Contracts.Alerts;

namespace PersonIdentificationDashboard.Alerts;

/// <summary>
/// Takes messages off the queue, one at a time so that a deletion never overtakes a sighting. A
/// message is removed only once it is stored; one that cannot be read goes to the dead letter queue.
/// </summary>
public sealed class AlertConsumer(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    ILogger<AlertConsumer> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:Host"] ?? "localhost",
            Port = configuration.GetValue("RabbitMq:Port", 5672),
            UserName = configuration["RabbitMq:UserName"] ?? "guest",
            Password = configuration["RabbitMq:Password"] ?? "guest",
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
            AlertQueue.DeadLetterName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(
            AlertQueue.Name, durable: true, exclusive: false, autoDelete: false, AlertQueue.Arguments(),
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, 1, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                await HandleAsync(delivery.BasicProperties.Type, delivery.Body, stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                logger.LogError(ex, "Unreadable message moved to {Queue}", AlertQueue.DeadLetterName);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not store a message, it will be delivered again");
                await Task.Delay(RetryDelay, stoppingToken);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(AlertQueue.Name, autoAck: false, consumer, stoppingToken);
        logger.LogInformation("Listening on queue {Queue}", AlertQueue.Name);
    }

    private async Task HandleAsync(string? type, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var alerts = scope.ServiceProvider.GetRequiredService<AlertRepository>();

        switch (type)
        {
            case AlertQueue.SightingType:
                var sighting = JsonSerializer.Deserialize<AlertSighting>(body.Span);
                if (sighting is not { Person: not null, Cases: not null })
                {
                    throw new JsonException("Incomplete sighting.");
                }

                await alerts.RecordAsync(sighting, cancellationToken);
                break;

            case AlertQueue.PersonDeletedType:
                var deleted = JsonSerializer.Deserialize<PersonDeleted>(body.Span)
                    ?? throw new JsonException("Empty deletion.");
                await alerts.DeletePersonAsync(deleted.PersonId, cancellationToken);
                break;

            default:
                throw new NotSupportedException($"Unknown message type '{type}'.");
        }
    }
}
