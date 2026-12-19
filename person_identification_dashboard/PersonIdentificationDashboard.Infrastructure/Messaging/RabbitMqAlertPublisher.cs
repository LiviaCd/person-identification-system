using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Contracts.Messaging;

namespace PersonIdentificationDashboard.Infrastructure.Messaging;

/// <summary>
/// Moves saved messages to the queue, oldest first. A message is deleted only after the broker has
/// confirmed it, so one may be sent twice but none is lost.
/// </summary>
public sealed class RabbitMqAlertPublisher(
    IServiceScopeFactory scopes,
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqAlertPublisher> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(1);

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.Host))
        {
            logger.LogWarning("RabbitMq:Host is not set: alert messages are kept until it is");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await SendPendingAsync(stoppingToken) == 0)
                {
                    await Task.Delay(IdleDelay, stoppingToken);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not send to RabbitMQ, trying again: {Error}", ex.Message);
                await DisconnectAsync();
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private async Task<int> SendPendingAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IOutboxStore>();
        var pending = await store.PendingAsync(OutboxDestination.Alerts, 50, cancellationToken);
        foreach (var message in pending)
        {
            await PublishAsync(message, cancellationToken);
            await store.RemoveAsync(message.Id, cancellationToken);
        }

        return pending.Count;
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
