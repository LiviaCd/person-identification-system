using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Infrastructure.Recognition;

/// <summary>The Recognition service, seen from the Dashboard.</summary>
public sealed class HttpRecognitionService(HttpClient http, IOptions<RecognitionApiOptions> options) : IRecognitionService
{
    public Task<FaceMatch> IdentifyAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken) =>
        SendAsync<FaceMatch>(HttpMethod.Post, RecognitionApi.IdentifyFrame,
            JsonContent.Create(FaceCrop.Around(frame, face)), cancellationToken)!;

    public async Task<FaceMatch?> IdentifyPhotoAsync(Stream photo, CancellationToken cancellationToken) =>
        await SendAsync<FaceMatch>(HttpMethod.Post, RecognitionApi.IdentifyPhoto, await CopyAsync(photo, cancellationToken), cancellationToken);

    public async Task<EnrolledFace?> EnrollAsync(Guid personId, Stream photo, CancellationToken cancellationToken) =>
        await SendAsync<EnrolledFace>(HttpMethod.Post, RecognitionApi.PersonFaces(personId), await CopyAsync(photo, cancellationToken), cancellationToken);

    public async Task<IReadOnlyList<EnrolledFace>> GetFacesAsync(
        IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        (await SendAsync<List<EnrolledFace>>(HttpMethod.Post, RecognitionApi.QueryFaces,
            JsonContent.Create(personIds), cancellationToken))!;

    public async Task RemovePersonAsync(Guid personId, CancellationToken cancellationToken) =>
        await SendAsync<object>(HttpMethod.Delete, RecognitionApi.Person(personId), null, cancellationToken);

    public async Task ImportAsync(IReadOnlyList<ImportedTemplate> templates, CancellationToken cancellationToken) =>
        await SendAsync<object>(HttpMethod.Post, RecognitionApi.ImportFaces, JsonContent.Create(templates), cancellationToken);

    private static async Task<HttpContent> CopyAsync(Stream photo, CancellationToken cancellationToken)
    {
        var copy = new MemoryStream();
        await photo.CopyToAsync(copy, cancellationToken);
        return new ByteArrayContent(copy.ToArray());
    }

    /// <summary>Null when the service answers that there is nothing to return.</summary>
    private async Task<T?> SendAsync<T>(HttpMethod method, string path, HttpContent? content, CancellationToken cancellationToken)
        where T : class
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Url))
        {
            throw new RecognitionUnavailableException("Recognition:Url is not set.");
        }

        try
        {
            using var request = new HttpRequestMessage(method, new Uri(new Uri(settings.Url), path)) { Content = content };
            request.Headers.Add(RecognitionApi.ApiKeyHeader, settings.ApiKey);
            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            return response.StatusCode == HttpStatusCode.NoContent
                ? null
                : await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException
            && !cancellationToken.IsCancellationRequested)
        {
            throw new RecognitionUnavailableException("The Recognition service did not answer.", ex);
        }
    }
}
