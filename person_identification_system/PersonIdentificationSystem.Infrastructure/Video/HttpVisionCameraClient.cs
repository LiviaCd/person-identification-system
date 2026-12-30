using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Infrastructure.Video;

/// <summary>The Vision service, seen from the Dashboard.</summary>
public sealed class HttpVisionCameraClient(HttpClient http, IOptions<VisionOptions> options) : IVisionCameraClient
{
    public Task SetAsync(CameraRegistration camera, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Put, VisionApi.Camera(camera.Id), JsonContent.Create(camera), cancellationToken);

    public Task RemoveAsync(Guid cameraId, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Delete, VisionApi.Camera(cameraId), null, cancellationToken);

    public Task ReplaceAllAsync(IReadOnlyList<CameraRegistration> cameras, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Put, VisionApi.Cameras, JsonContent.Create(cameras), cancellationToken);

    private async Task SendAsync(HttpMethod method, string path, HttpContent? content, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Url))
        {
            throw new InvalidOperationException("Vision:Url is not set.");
        }

        using var request = new HttpRequestMessage(method, new Uri(new Uri(settings.Url), path)) { Content = content };
        request.Headers.Add(DashboardApi.ApiKeyHeader, settings.ApiKey);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
