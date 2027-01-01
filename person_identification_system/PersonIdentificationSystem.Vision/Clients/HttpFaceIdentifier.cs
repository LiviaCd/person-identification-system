using PersonIdentificationSystem.Contracts.Organizations;
using System.Net.Http.Json;
using System.Text.Json;
using PersonIdentificationSystem.Contracts.Recognition;

namespace PersonIdentificationSystem.Vision.Clients;

public sealed class HttpFaceIdentifier(HttpClient http, IConfiguration configuration) : IFaceIdentifier
{
    public async Task<FaceMatch> IdentifyAsync(RawImageFrame frame, DetectedFace face, Guid organizationId, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post, new Uri(new Uri(configuration["Recognition:Url"]!), RecognitionApi.IdentifyFrame))
            {
                Content = JsonContent.Create(FaceCrop.Around(frame, face)),
            };
            request.Headers.Add(RecognitionApi.ApiKeyHeader, configuration["Recognition:ApiKey"]);
            request.Headers.Add(OrganizationHeader.Name, organizationId.ToString());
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
