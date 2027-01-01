using PersonIdentificationSystem.Contracts.Organizations;
using PersonIdentificationSystem.Application.Common.Interfaces;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PersonIdentificationSystem.Contracts.Alerts;

namespace PersonIdentificationSystem.Infrastructure.Messaging;

/// <summary>Reads the alerts from the Alerts service.</summary>
public sealed class HttpAlertFeed(HttpClient http, IOptions<AlertsApiOptions> options, ICurrentOrganization organization) : IAlertFeed
{
    public const string ApiKeyHeader = "X-Api-Key";

    public async Task<IReadOnlyList<CaseAlert>> LatestAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Url))
        {
            throw new AlertsUnavailableException("Alerts:Url is not set.");
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(settings.Url), "/api/alerts"));
            request.Headers.Add(ApiKeyHeader, settings.ApiKey);
            request.Headers.Add(OrganizationHeader.Name, (organization.Id ?? Guid.Empty).ToString());
            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<CaseAlert>>(cancellationToken) ?? [];
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException
            && !cancellationToken.IsCancellationRequested)
        {
            throw new AlertsUnavailableException("The Alerts service did not answer.", ex);
        }
    }
}
