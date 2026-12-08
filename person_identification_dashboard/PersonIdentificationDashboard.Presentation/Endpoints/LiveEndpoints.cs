using PersonIdentificationDashboard.Application.LiveIdentification;
using PersonIdentificationDashboard.Presentation.Auth;

namespace PersonIdentificationDashboard.Presentation.Endpoints;

public static class LiveEndpoints
{
    public static RouteGroupBuilder MapLiveEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/live-sessions").WithTags("Live identification")
            .RequireAuthorization(Policies.Biometrics);

        group.MapPost("/", (StartLiveSessionRequest request, ILiveIdentificationSessionManager manager) =>
        {
            var sessionId = manager.StartSession(request.VideoSource);
            return TypedResults.Created($"/api/live-sessions/{sessionId}/snapshot", new { sessionId });
        });

        group.MapDelete("/{id:guid}", (Guid id, ILiveIdentificationSessionManager manager) =>
            manager.StopSession(id) ? TypedResults.NoContent() : Results.NotFound());

        group.MapGet("/{id:guid}/snapshot", (Guid id, ILiveIdentificationSessionManager manager) =>
        {
            var snapshot = manager.GetSnapshot(id);
            return snapshot is null ? Results.NotFound() : Results.Ok(snapshot);
        });

        group.MapGet("/{id:guid}/frame", (Guid id, ILiveIdentificationSessionManager manager) =>
        {
            var frame = manager.GetLatestFrame(id);
            return frame is null ? Results.NotFound() : Results.Bytes(frame, "image/jpeg");
        });

        // MJPEG: one long response that the browser's <img> redraws on every new frame.
        group.MapGet("/{id:guid}/stream", async (
            Guid id,
            HttpContext context,
            ILiveIdentificationSessionManager manager,
            IHostApplicationLifetime lifetime) =>
        {
            if (manager.GetSnapshot(id) is null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            // Also end on shutdown, so an open preview does not delay it.
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(
                context.RequestAborted, lifetime.ApplicationStopping);

            context.Response.ContentType = "multipart/x-mixed-replace; boundary=frame";
            context.Response.Headers.CacheControl = "no-store";

            try
            {
                await foreach (var jpeg in manager.StreamFramesAsync(id, cts.Token))
                {
                    var header = $"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {jpeg.Length}\r\n\r\n";
                    await context.Response.WriteAsync(header, cts.Token);
                    await context.Response.Body.WriteAsync(jpeg, cts.Token);
                    await context.Response.WriteAsync("\r\n", cts.Token);
                    await context.Response.Body.FlushAsync(cts.Token);
                }
            }
            catch (OperationCanceledException)
            {
                // The viewer left or the app is stopping.
            }
        });

        return group;
    }
}

public sealed record StartLiveSessionRequest(string VideoSource);
