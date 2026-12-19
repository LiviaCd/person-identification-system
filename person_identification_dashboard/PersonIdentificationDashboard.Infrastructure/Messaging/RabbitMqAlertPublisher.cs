using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using PersonIdentificationDashboard.Contracts.Alerts;

namespace PersonIdentificationDashboard.Infrastructure.Messaging;

/// <summary>Moves messages from the outbox to the queue, one at a time and in order.</summary>
public sealed class RabbitMqAlertPublisher(
    AlertOutbox outbox,
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqAlertPublisher> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var configured = !string.IsNullOrWhiteSpace(options.Value.Host);
        if (!configured)
        {
            logger.LogWarning("RabbitMq:Host is not set: no alerts will be raised");
        }

        await foreach (var message in outbox.Messages.ReadAllAsync(stoppingToken))
        {
            while (configured)
            {
                try
                {
                    await PublishAsync(message, stoppingToken);
                    break;
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning("Could not reach RabbitMQ, trying again: {Error}", ex.Message);
                    await DisconnectAsync();
                    await Task.Delay(RetryDelay, stoppingToken);
                }
            }
        }
    }

    private async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var channel = _channel ?? await ConnectAsync(cancellationToken);
        var properties = new BasicProperties { Persistent = true, Type = message.Type };

        // With confirmations on, this throws unless the broker has taken the message.
        await channel.BasicPublishAsync(
            string.Empty, AlertQueue.Name, mandatory: true, properties, message.Body, cancellationToken);
    }

    private async Task<IChannel> ConnectAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var factory = new ConnectionFactory
        {
            HostName = settings.Host!,
            Port = settings.Port,
            UserName = settings.UserName,
            Password = settings.Password,
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);
        var channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        // Declared here too, so that nothing is lost if Alerts has never started.
        await channel.QueueDeclareAsync(
            AlertQueue.DeadLetterName, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(
            AlertQueue.Name, durable: true, exclusive: false, autoDelete: false, AlertQueue.Arguments(),
            cancellationToken: cancellationToken);

        return _channel = channel;
    }

    private async Task DisconnectAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _connection = null;
        _channel = null;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await DisconnectAsync();
    }
}
