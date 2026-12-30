using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Faces;
using PersonIdentificationSystem.Inference;
using PersonIdentificationSystem.Inference.Patterns.Creational.Singleton;
using PersonIdentificationSystem.Recognition;

var builder = WebApplication.CreateBuilder(args);

var apiKey = builder.Configuration["Recognition:ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
{
    throw new InvalidOperationException("Set Recognition:ApiKey. This service holds biometric data.");
}

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Set ConnectionStrings:Default to the PostgreSQL database of this service.");
}

builder.Services.AddDbContext<RecognitionDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<RecognitionDbContext>());
builder.Services.AddScoped<IFaceTemplateRepository, FaceTemplateRepository>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(_ => FaceModels.Instance);
builder.Services.AddSingleton<IFaceEmbedder, FaceAiSharpFaceRecognitionService>();
builder.Services.AddScoped<RecognitionService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<RecognitionDbContext>().Database.EnsureCreatedAsync();
}

var expected = Encoding.UTF8.GetBytes(apiKey);
app.Use(async (context, next) =>
{
    var given = Encoding.UTF8.GetBytes(context.Request.Headers[RecognitionApi.ApiKeyHeader].ToString());
    if (!CryptographicOperations.FixedTimeEquals(given, expected))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    await next(context);
});

app.MapRecognitionEndpoints();

app.Run();
