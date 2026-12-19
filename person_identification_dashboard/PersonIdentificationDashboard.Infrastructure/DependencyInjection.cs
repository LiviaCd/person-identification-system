using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Infrastructure.Messaging;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Application.LiveIdentification;
using PersonIdentificationDashboard.Contracts.Vision;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Inference;
using PersonIdentificationDashboard.Inference.Patterns.Creational.Singleton;
using PersonIdentificationDashboard.Infrastructure.Recognition;
using PersonIdentificationDashboard.Infrastructure.Common;
using PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;
using PersonIdentificationDashboard.Infrastructure.Video;

namespace PersonIdentificationDashboard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(_ => FaceModels.Instance);
        services.AddSingleton<IFaceLocator, FaceAiSharpFaceRecognitionService>();

        services.Configure<RecognitionApiOptions>(configuration.GetSection("Recognition"));
        services.AddHttpClient<HttpRecognitionService>(client => client.Timeout = TimeSpan.FromSeconds(20));
        services.AddTransient<IRecognitionService>(provider => provider.GetRequiredService<HttpRecognitionService>());
        services.AddHostedService<RecognitionSyncWorker>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddSingleton<IVideoFrameSourceFactory, OpenCvVideoFrameSourceFactory>();
        services.AddSingleton<ILiveIdentificationSessionManager, LiveIdentificationSessionManager>();

        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
        services.Configure<AlertsApiOptions>(configuration.GetSection("Alerts"));
        services.AddHostedService<RabbitMqAlertPublisher>();
        services.AddHttpClient<IAlertFeed, HttpAlertFeed>(client => client.Timeout = TimeSpan.FromSeconds(5));

        return services;
    }
}
