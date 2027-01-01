using PersonIdentificationSystem.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Infrastructure.Messaging;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Infrastructure.Recognition;
using PersonIdentificationSystem.Infrastructure.Common;
using PersonIdentificationSystem.Infrastructure.Video;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Infrastructure.Patterns.Structural.Adapter;

namespace PersonIdentificationSystem.Infrastructure;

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

        services.AddTransient<ICameraProbe, TcpCameraProbe>();
        services.AddTransient<ICameraProbe, FileCameraProbe>();
        services.AddHttpClient<HttpCameraProbe>(client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddTransient<ICameraProbe>(provider => provider.GetRequiredService<HttpCameraProbe>());

        services.Configure<VisionOptions>(configuration.GetSection("Vision"));
        // No overall timeout: the video preview is one response that lasts as long as it is watched.
        services.AddHttpClient(nameof(VisionOptions), client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(5) });
        services.AddHttpClient<IVisionCameraClient, HttpVisionCameraClient>(client => client.Timeout = TimeSpan.FromSeconds(5));
        services.AddHostedService<CameraSyncWorker>();
        services.AddHostedService<UnknownImageCleanupWorker>();
        services.AddHttpClient<IAlertFeed, HttpAlertFeed>(client => client.Timeout = TimeSpan.FromSeconds(5));

        return services;
    }
}
