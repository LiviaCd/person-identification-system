using System.Net.Http.Json;
using System.Text.Json;
using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Vision.Clients;

public sealed class HttpFaceIdentifier(HttpClient http, IConfiguration configuration) : IFaceIdentifier
{
    public async Task<FaceMatch> IdentifyAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post, new Uri(new Uri(configuration["Recognition:Url"]!), RecognitionApi.IdentifyFrame))
            {
                Content = JsonContent.Create(FaceCrop.Around(frame, face)),
            };
            request.Headers.Add(RecognitionApi.ApiKeyHeader, configuration["Recognition:ApiKey"]);
            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<FaceMatch>(cancellationToken))!;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException
            && !cancellationToken.IsCancellationRequested)
        {
            throw new RecognitionUnavailableException("The Recognition service did not answer.", ex);
        }
    }
}
