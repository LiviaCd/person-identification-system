using PersonIdentificationSystem.Contracts.Organizations;
using PersonIdentificationSystem.Vision.Cameras;

namespace PersonIdentificationSystem.Vision;

public static class LiveSessionEndpoints
{
    public static void MapLiveSessionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/live-sessions");

        // A session is reached only by its own organization; to anyone else it does not exist.
        group.AddEndpointFilter(async (context, next) =>
        {
            var request = context.HttpContext.Request;
            if (Organization(request) is not { } organizationId)
            {
                return Results.Problem(title: "Say which organization is asking.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (request.RouteValues.TryGetValue("id", out var value)
                && Guid.TryParse(value?.ToString(), out var sessionId)
                && context.HttpContext.RequestServices.GetRequiredService<ILiveIdentificationSessionManager>()
                    .FindOrganization(sessionId) != organizationId)
            {
                return Results.NotFound();
            }

            return await next(context);
        });

        group.MapPost("/", (StartLiveSessionRequest request, HttpRequest http, ILiveIdentificationSessionManager manager, ICameraRegistry cameras) =>
        {
            var organizationId = Organization(http)!.Value;
            var source = request.VideoSource;
            string? label = null;

            if (request.CameraId is { } cameraId)
            {
                if (cameras.Find(cameraId) is not { } camera || camera.OrganizationId != organizationId)
                {
                    return Results.Problem(title: "Vision does not know this camera.", statusCode: StatusCodes.Status404NotFound);
                }

                // A camera is opened once: a second viewer joins the session that is already running.
                if (manager.FindRunningSession(cameraId) is { } running)
                {
                    return Results.Created($"/api/live-sessions/{running}/snapshot", new { sessionId = running });
                }

                source = camera.Source;
                label = camera.Name;
            }

            if (string.IsNullOrWhiteSpace(source))
            {
                return Results.Problem(title: "Give a video source or a camera.", statusCode: StatusCodes.Status400BadRequest);
            }

            try
            {
                var sessionId = manager.StartSession(source, request.CameraId, label, organizationId);
                return Results.Created($"/api/live-sessions/{sessionId}/snapshot", new { sessionId });
            }
            catch (VideoSourceNotAvailableException ex)
            {
                // The message holds the source. For a registered camera that may be a password nobody typed here.
                return Results.Problem(
                    title: request.CameraId is null ? ex.Message : "Vision could not open this camera.",
                    statusCode: StatusCodes.Status400BadRequest);
            }
        });

        group.MapDelete("/{id:guid}", (Guid id, ILiveIdentificationSessionManager manager) =>
            manager.StopSession(id) ? Results.NoContent() : Results.NotFound());

        group.MapGet("/{id:guid}/snapshot", (Guid id, ILiveIdentificationSessionManager manager) =>
            manager.GetSnapshot(id) is { } snapshot ? Results.Ok(snapshot) : Results.NotFound());

        group.MapGet("/{id:guid}/frame", (Guid id, ILiveIdentificationSessionManager manager) =>
            manager.GetLatestFrame(id) is { } frame ? Results.Bytes(frame, "image/jpeg") : Results.NotFound());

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
    }

    private static Guid? Organization(HttpRequest request) =>
        Guid.TryParse(request.Headers[OrganizationHeader.Name], out var id) && id != Guid.Empty ? id : null;
}
