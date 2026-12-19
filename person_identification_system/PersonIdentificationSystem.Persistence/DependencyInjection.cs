using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Messaging;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Persistence.Outbox;
using PersonIdentificationSystem.Domain.Common;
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
