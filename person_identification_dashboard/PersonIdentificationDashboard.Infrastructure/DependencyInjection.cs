using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Infrastructure.Messaging;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Application.LiveIdentification;
using PersonIdentificationDashboard.Application.Recognition;
using PersonIdentificationDashboard.Contracts.Vision;
using PersonIdentificationDashboard.Infrastructure.Common;
using PersonIdentificationDashboard.Infrastructure.FaceRecognition;
using PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;
using PersonIdentificationDashboard.Infrastructure.Patterns.Creational.Singleton;
using PersonIdentificationDashboard.Infrastructure.Video;

namespace PersonIdentificationDashboard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(_ => FaceModels.Instance);
        services.AddSingleton<FaceAiSharpFaceRecognitionService>();
        services.AddSingleton<IFaceLocator>(provider => provider.GetRequiredService<FaceAiSharpFaceRecognitionService>());
        services.AddSingleton<IFaceEmbedder>(provider => provider.GetRequiredService<FaceAiSharpFaceRecognitionService>());
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddSingleton<IVideoFrameSourceFactory, OpenCvVideoFrameSourceFactory>();
        services.AddSingleton<ILiveIdentificationSessionManager, LiveIdentificationSessionManager>();

        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
        services.Configure<AlertsApiOptions>(configuration.GetSection("Alerts"));
        services.AddSingleton<AlertOutbox>();
        services.AddSingleton<IAlertOutbox>(provider => provider.GetRequiredService<AlertOutbox>());
        services.AddHostedService<RabbitMqAlertPublisher>();
        services.AddHttpClient<IAlertFeed, HttpAlertFeed>(client => client.Timeout = TimeSpan.FromSeconds(5));

        return services;
    }
}
