using System.Net.Http.Headers;
using System.Text;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Infrastructure.Patterns.Structural.Adapter;

/// <summary>Adapter: makes <see cref="HttpClient"/> answer "can this stream be reached?" by reading only the response headers.</summary>
public sealed class HttpCameraProbe(HttpClient client) : ICameraProbe
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public CameraKind Kind => CameraKind.HttpStream;

    public async Task<CameraProbeResult> CheckAsync(string address, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            using var request = BuildRequest(address);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            return response.IsSuccessStatusCode
                ? new CameraProbeResult(true)
                : new CameraProbeResult(false, $"The camera answered with HTTP {(int)response.StatusCode}.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new CameraProbeResult(false, "The camera did not answer in time.");
        }
        catch (HttpRequestException)
        {
            return new CameraProbeResult(false, "The camera could not be reached.");
        }
    }

    /// <summary>HttpClient ignores the user name and password of a URL, so they are sent as Basic authentication.</summary>
    private static HttpRequestMessage BuildRequest(string address)
    {
        var uri = new Uri(address);
        var request = new HttpRequestMessage(HttpMethod.Get, new UriBuilder(uri) { UserName = string.Empty, Password = string.Empty }.Uri);

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var credentials = Uri.UnescapeDataString(uri.UserInfo);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials)));
        }

        return request;
    }
}
