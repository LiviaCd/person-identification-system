using PersonIdentificationSystem.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Messaging;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Persistence.Outbox;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Identification;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Domain.Users;
using PersonIdentificationSystem.Persistence.Repositories;

namespace PersonIdentificationSystem.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Set ConnectionStrings:Default to the PostgreSQL database of the Dashboard.");
        }

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<ICameraRepository, CameraRepository>();
        services.AddScoped<IIdentificationAttemptRepository, IdentificationAttemptRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IZoneRepository, ZoneRepository>();
        services.AddScoped<IAccessGrantRepository, AccessGrantRepository>();
        services.AddScoped<IAccessEventRepository, AccessEventRepository>();
        services.AddScoped<ICaseFileRepository, CaseFileRepository>();
        services.AddScoped<IAlertOutbox, AlertOutbox>();
        services.AddScoped<IRecognitionOutbox, RecognitionOutbox>();
        services.AddScoped<IOutboxStore, OutboxStore>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
