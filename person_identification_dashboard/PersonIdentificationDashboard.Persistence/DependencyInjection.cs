using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Contracts.Messaging;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Persistence.Outbox;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Identification;
using PersonIdentificationDashboard.Domain.Cases;
using PersonIdentificationDashboard.Domain.Persons;
using PersonIdentificationDashboard.Domain.Users;
using PersonIdentificationDashboard.Persistence.Repositories;

namespace PersonIdentificationDashboard.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Data Source=person_identification.db";

        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IIdentificationAttemptRepository, IdentificationAttemptRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICaseFileRepository, CaseFileRepository>();
        services.AddScoped<IAlertOutbox, AlertOutbox>();
        services.AddScoped<IRecognitionOutbox, RecognitionOutbox>();
        services.AddScoped<IOutboxStore, OutboxStore>();
        services.AddScoped<ILegacyTemplateSource, LegacyTemplateSource>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
