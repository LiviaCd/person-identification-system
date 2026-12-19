using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Infrastructure.Messaging;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Infrastructure.Recognition;
using PersonIdentificationDashboard.Infrastructure.Common;
using PersonIdentificationDashboard.Infrastructure.Video;

namespace PersonIdentificationDashboard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RecognitionApiOptions>(configuration.GetSection("Recognition"));
        services.AddHttpClient<HttpRecognitionService>(client => client.Timeout = TimeSpan.FromSeconds(20));
        services.AddTransient<IRecognitionService>(provider => provider.GetRequiredService<HttpRecognitionService>());
        services.AddHostedService<RecognitionSyncWorker>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
        services.Configure<AlertsApiOptions>(configuration.GetSection("Alerts"));
        services.AddHostedService<RabbitMqAlertPublisher>();
        services.AddHostedService<SightingConsumer>();

        services.Configure<VisionOptions>(configuration.GetSection("Vision"));
        // No overall timeout: the video preview is one response that lasts as long as it is watched.
        services.AddHttpClient(nameof(VisionOptions), client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(5) });
        services.AddHttpClient<IAlertFeed, HttpAlertFeed>(client => client.Timeout = TimeSpan.FromSeconds(5));

        return services;
    }
}
