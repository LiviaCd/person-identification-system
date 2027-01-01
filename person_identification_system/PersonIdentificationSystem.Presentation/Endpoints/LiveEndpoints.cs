using PersonIdentificationSystem.Contracts.Organizations;
using PersonIdentificationSystem.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Infrastructure.Video;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Endpoints;

/// <summary>
/// The browser talks only to the Dashboard, which checks who is asking and passes the request on to
/// the Vision service.
/// </summary>
public static class LiveEndpoints
{
    public static RouteGroupBuilder MapLiveEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/live-sessions").WithTags("Live identification")
            .RequireAuthorization(Policies.Biometrics);

        group.MapPost("/", (HttpContext context) => Forward(context, "/api/live-sessions"));
        group.MapDelete("/{id:guid}", (Guid id, HttpContext context) => Forward(context, $"/api/live-sessions/{id}"));
        group.MapGet("/{id:guid}/snapshot", (Guid id, HttpContext context) => Forward(context, $"/api/live-sessions/{id}/snapshot"));
        group.MapGet("/{id:guid}/frame", (Guid id, HttpContext context) => Forward(context, $"/api/live-sessions/{id}/frame"));
        group.MapGet("/{id:guid}/stream", (Guid id, HttpContext context) => Forward(context, $"/api/live-sessions/{id}/stream"));

        return group;
    }

    private static async Task Forward(HttpContext context, string path)
    {
        var services = context.RequestServices;
        var options = services.GetRequiredService<IOptions<VisionOptions>>().Value;
        var lifetime = services.GetRequiredService<IHostApplicationLifetime>();

        // Also end on shutdown, so an open preview does not delay it.
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, lifetime.ApplicationStopping);

        try
        {
            if (string.IsNullOrWhiteSpace(options.Url))
            {
                throw new HttpRequestException("Vision:Url is not set.");
            }

            using var request = new HttpRequestMessage(new HttpMethod(context.Request.Method), new Uri(new Uri(options.Url), path));
            request.Headers.Add(DashboardApi.ApiKeyHeader, options.ApiKey);
            // Set here from the signed-in user, never taken from the browser.
            request.Headers.Add(OrganizationHeader.Name, services.GetRequiredService<ICurrentOrganization>().Id?.ToString() ?? string.Empty);
            if (HttpMethods.IsPost(context.Request.Method))
            {
                request.Content = new StreamContent(context.Request.Body);
                request.Content.Headers.TryAddWithoutValidation("Content-Type", context.Request.ContentType);
            }

            using var client = services.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(VisionOptions));
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);

            context.Response.StatusCode = (int)response.StatusCode;
            context.Response.ContentType = response.Content.Headers.ContentType?.ToString();
            context.Response.Headers.CacheControl = "no-store";
            await response.Content.CopyToAsync(context.Response.Body, cts.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException && !context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new { title = "The video service is not answering." }, cts.Token);
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or HttpRequestException)
        {
            // The viewer left, the app is stopping, or the video service went away mid-stream.
        }
    }
}
