using PersonIdentificationSystem.Contracts.Organizations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Alerts;

var builder = WebApplication.CreateBuilder(args);

var apiKey = builder.Configuration["Alerts:ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
{
    throw new InvalidOperationException("Set Alerts:ApiKey. The alerts hold names, so they are not served without one.");
}

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Set ConnectionStrings:Default to the PostgreSQL database of this service.");
}

builder.Services.AddDbContext<AlertsDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<AlertRepository>();
builder.Services.AddHostedService<AlertConsumer>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AlertsDbContext>().Database.MigrateAsync();
}

var expected = Encoding.UTF8.GetBytes(apiKey);

app.MapGet("/api/alerts", async (HttpRequest request, AlertRepository alerts, CancellationToken cancellationToken) =>
    CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(request.Headers["X-Api-Key"].ToString()), expected)
        ? Results.Ok(await alerts.LatestAsync(
            Guid.TryParse(request.Headers[OrganizationHeader.Name], out var organizationId) ? organizationId : Guid.Empty,
            cancellationToken))
        : Results.Unauthorized());

app.Run();
