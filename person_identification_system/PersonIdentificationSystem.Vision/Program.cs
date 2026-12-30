using System.Security.Cryptography;
using System.Text;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Inference;
using PersonIdentificationSystem.Inference.Patterns.Creational.Singleton;
using PersonIdentificationSystem.Vision;
using PersonIdentificationSystem.Vision.Cameras;
using PersonIdentificationSystem.Vision.Sessions;

var builder = WebApplication.CreateBuilder(args);

foreach (var key in new[] { "Vision:ApiKey", "Recognition:Url", "Recognition:ApiKey", "Dashboard:Url" })
{
    if (string.IsNullOrWhiteSpace(builder.Configuration[key]))
    {
        throw new InvalidOperationException($"Set {key}.");
    }
}

builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(_ => FaceModels.Instance);
builder.Services.AddSingleton<IFaceLocator, FaceAiSharpFaceRecognitionService>();
builder.Services.AddSingleton<IVideoFrameSourceFactory, OpenCvVideoFrameSourceFactory>();
builder.Services.AddSingleton<ILiveIdentificationSessionManager, LiveIdentificationSessionManager>();
builder.Services.AddSingleton<TrackIdentifier>();
builder.Services.AddSingleton<ICameraRegistry, CameraRegistry>();
builder.Services.AddSingleton<CameraSynchronizer>();
builder.Services.AddSingleton<MonitoredCameraStarter>();
builder.Services.AddHostedService<CameraMonitor>();

builder.Services.AddHttpClient<IFaceIdentifier, HttpFaceIdentifier>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient(nameof(HttpPersonDirectory), client => client.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddSingleton<IPersonDirectory, HttpPersonDirectory>();

builder.Services.AddSingleton<SightingOutbox>();
builder.Services.AddSingleton<ISightingOutbox>(provider => provider.GetRequiredService<SightingOutbox>());
builder.Services.AddHostedService<SightingPublisher>();

var app = builder.Build();

var expected = Encoding.UTF8.GetBytes(app.Configuration["Vision:ApiKey"]!);
app.Use(async (context, next) =>
{
    var given = Encoding.UTF8.GetBytes(context.Request.Headers[DashboardApi.ApiKeyHeader].ToString());
    if (!CryptographicOperations.FixedTimeEquals(given, expected))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    await next(context);
});

app.MapLiveSessionEndpoints();
app.MapCameraEndpoints();

app.Run();
