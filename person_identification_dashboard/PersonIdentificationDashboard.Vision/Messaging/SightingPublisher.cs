using System.Text.Json;
using RabbitMQ.Client;
using PersonIdentificationDashboard.Contracts.Vision;

namespace PersonIdentificationDashboard.Vision.Messaging;

public sealed class SightingPublisher(
    SightingOutbox outbox,
    IConfiguration configuration,
    ILogger<SightingPublisher> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var sighting in outbox.Sightings.ReadAllAsync(stoppingToken))
        {
            while (true)
            {
                try
                {
                    var channel = _channel ?? await ConnectAsync(stoppingToken);

                    // With confirmations on, this throws unless the broker has taken the message.
                    await channel.BasicPublishAsync(
                        string.Empty, SightingQueue.Name, mandatory: true, new BasicProperties { Persistent = true },
                        JsonSerializer.SerializeToUtf8Bytes(sighting), stoppingToken);
                    break;
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning("Could not send to RabbitMQ, trying again: {Error}", ex.Message);
                    await DisconnectAsync();
                    await Task.Delay(RetryDelay, stoppingToken);
                }
            }
        }
    }

    private async Task<IChannel> ConnectAsync(CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:Host"] ?? "localhost",
            Port = configuration.GetValue("RabbitMq:Port", 5672),
            UserName = configuration["RabbitMq:UserName"] ?? "guest",
            Password = configuration["RabbitMq:Password"] ?? "guest",
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);
        var channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        await channel.QueueDeclareAsync(
            SightingQueue.DeadLetterName, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(
            SightingQueue.Name, durable: true, exclusive: false, autoDelete: false, SightingQueue.Arguments(),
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
