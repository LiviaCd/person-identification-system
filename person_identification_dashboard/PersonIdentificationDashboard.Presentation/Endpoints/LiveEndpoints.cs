using PersonIdentificationDashboard.Application.LiveIdentification;

namespace PersonIdentificationDashboard.Presentation.Endpoints;

public static class LiveEndpoints
{
    public static RouteGroupBuilder MapLiveEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/live-sessions").WithTags("Live identification");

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

        return group;
    }
}

public sealed record StartLiveSessionRequest(string VideoSource);
