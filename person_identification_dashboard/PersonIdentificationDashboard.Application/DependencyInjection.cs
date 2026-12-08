using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationDashboard.Application.Common.Behaviors;
using PersonIdentificationDashboard.Application.Identification;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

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

        services.AddSingleton<AlertStore>();
        services.AddScoped<IIdentificationObserver, CaseAlertObserver>();
        services.AddScoped<IIdentificationObserver, IdentificationLogObserver>();
        services.AddScoped<IdentificationSubject>();

        return services;
    }
}
