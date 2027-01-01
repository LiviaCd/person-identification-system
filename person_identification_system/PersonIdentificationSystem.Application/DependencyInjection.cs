using PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;
using PersonIdentificationSystem.Application.Access;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cases;
using PersonIdentificationSystem.Application.Common.Behaviors;
using PersonIdentificationSystem.Application.Identification;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(applicationAssembly);
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(applicationAssembly);

        services.AddScoped<CameraPlacement>();
        services.AddScoped<IdentificationWorkflow>();
        services.AddScoped<ISightingStrategy, PublicSafetySightingStrategy>();
        services.AddScoped<ISightingStrategy, AccessControlSightingStrategy>();
        services.AddScoped<SightingStrategies>();
        services.AddScoped<UnknownImageRetention>();
        services.AddSingleton(new AccessOptions());
        services.AddSingleton<ICameraTravelTimes, UnrestrictedCameraTravelTimes>();

        // Module boundaries. Extracting a module means replacing its registration with a client.
        services.AddScoped<IActiveCaseProvider, ActiveCaseProvider>();

        services.AddScoped<IIdentificationObserver, IdentificationLogObserver>();
        services.AddScoped<IdentificationSubject>();
        services.AddScoped<IIdentificationEventPublisher>(provider => provider.GetRequiredService<IdentificationSubject>());

        services.AddScoped<ICameraObserver, CameraLogObserver>();
        services.AddScoped<ICameraObserver, VisionCameraObserver>();
        services.AddScoped<ICameraEventPublisher, CameraSubject>();

        services.AddSingleton<IAlertViewStrategy, FullAccessAlertView>();
        services.AddSingleton<IAlertViewStrategy, MissingPersonsAlertView>();
        services.AddSingleton<IAlertViewStrategy, AnonymousAlertView>();

        return services;
    }
}
