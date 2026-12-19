using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationDashboard.Application.Cases;
using PersonIdentificationDashboard.Application.Common.Behaviors;
using PersonIdentificationDashboard.Application.Identification;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Strategy;
using PersonIdentificationDashboard.Application.Recognition;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Application;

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

        services.AddScoped<IdentificationWorkflow>();

        // Module boundaries. Extracting a module means replacing its registration with a client.
        services.AddScoped<IRecognitionService, RecognitionService>();
        services.AddScoped<IActiveCaseProvider, ActiveCaseProvider>();

        services.AddSingleton<AlertStore>();
        services.AddSingleton<IAlertFeed>(provider => provider.GetRequiredService<AlertStore>());
        services.AddScoped<IIdentificationObserver, CaseAlertObserver>();
        services.AddScoped<IIdentificationObserver, IdentificationLogObserver>();
        services.AddScoped<IdentificationSubject>();
        services.AddScoped<IIdentificationEventPublisher>(provider => provider.GetRequiredService<IdentificationSubject>());

        services.AddSingleton<IAlertViewStrategy, FullAccessAlertView>();
        services.AddSingleton<IAlertViewStrategy, MissingPersonsAlertView>();
        services.AddSingleton<IAlertViewStrategy, AnonymousAlertView>();

        return services;
    }
}
