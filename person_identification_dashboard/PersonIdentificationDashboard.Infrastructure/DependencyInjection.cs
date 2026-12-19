using Microsoft.Extensions.DependencyInjection;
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
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton(_ => FaceModels.Instance);
        services.AddSingleton<FaceAiSharpFaceRecognitionService>();
        services.AddSingleton<IFaceLocator>(provider => provider.GetRequiredService<FaceAiSharpFaceRecognitionService>());
        services.AddSingleton<IFaceEmbedder>(provider => provider.GetRequiredService<FaceAiSharpFaceRecognitionService>());
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddSingleton<IVideoFrameSourceFactory, OpenCvVideoFrameSourceFactory>();
        services.AddSingleton<ILiveIdentificationSessionManager, LiveIdentificationSessionManager>();

        return services;
    }
}
