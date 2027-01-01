using PersonIdentificationSystem.Contracts.Organizations;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Vision.Clients;

/// <summary>Asks the Dashboard for names, and remembers each for a short while.</summary>
public sealed class HttpPersonDirectory(
    IHttpClientFactory clients,
    IConfiguration configuration,
    IMemoryCache cache) : IPersonDirectory
{
    private static readonly TimeSpan Remembered = TimeSpan.FromSeconds(30);

    public async Task<string?> GetNameAsync(Guid personId, Guid organizationId, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue((organizationId, personId), out string? known))
        {
            return known;
        }

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get, new Uri(new Uri(configuration["Dashboard:Url"]!), DashboardApi.PersonName(personId)));
            request.Headers.Add(DashboardApi.ApiKeyHeader, configuration["Vision:ApiKey"]);
            request.Headers.Add(OrganizationHeader.Name, organizationId.ToString());
            using var http = clients.CreateClient(nameof(HttpPersonDirectory));
            using var response = await http.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            var name = (await response.Content.ReadFromJsonAsync<PersonName>(cancellationToken))!.FullName;
            cache.Set((organizationId, personId), name, Remembered);
            return name;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException
            && !cancellationToken.IsCancellationRequested)
        {
            throw new DashboardUnavailableException("The Dashboard did not answer.", ex);
        }
    }
}
