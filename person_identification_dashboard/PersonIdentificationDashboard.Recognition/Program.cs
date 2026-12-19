using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Inference;
using PersonIdentificationDashboard.Inference.Patterns.Creational.Singleton;
using PersonIdentificationDashboard.Recognition;

var builder = WebApplication.CreateBuilder(args);

var apiKey = builder.Configuration["Recognition:ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
{
    throw new InvalidOperationException("Set Recognition:ApiKey. This service holds biometric data.");
}

builder.Services.AddDbContext<RecognitionDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=recognition.db"));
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
