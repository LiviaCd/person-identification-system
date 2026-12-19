using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Identification;
using PersonIdentificationDashboard.Domain.Cases;
using PersonIdentificationDashboard.Domain.Faces;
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
        services.AddScoped<IFaceTemplateRepository, FaceTemplateRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
