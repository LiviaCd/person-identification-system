using MediatR;
using PersonIdentificationSystem.Application.Cameras.Commands.CheckCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RemoveCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.UpdateCamera;
using PersonIdentificationSystem.Application.Cameras.Queries.GetCameraById;
using PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Endpoints;

public static class CameraEndpoints
{
    public static RouteGroupBuilder MapCameraEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cameras").WithTags("Cameras")
            .RequireAuthorization(Policies.Biometrics);

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListCamerasQuery(), ct)));

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetCameraByIdQuery(id), ct)));

        // Changing cameras, and making the server open their addresses, is for administrators.
        group.MapPost("/", async (RegisterCameraRequest request, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(new RegisterCameraCommand(request.Name, request.Kind, request.Address, request.Location, request.Monitored, request.Latitude, request.Longitude, request.ZoneId, request.Direction), ct);
            return TypedResults.Created($"/api/cameras/{id}", new { id });
        }).RequireAuthorization(Policies.Administration);

        group.MapPut("/{id:guid}", async (Guid id, UpdateCameraRequest request, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new UpdateCameraCommand(id, request.Name, request.Location, request.Kind, request.Address, request.Monitored, request.Latitude, request.Longitude, request.ZoneId, request.Direction), ct);
            return TypedResults.NoContent();
        }).RequireAuthorization(Policies.Administration);

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new RemoveCameraCommand(id), ct);
            return TypedResults.NoContent();
        }).RequireAuthorization(Policies.Administration);

        group.MapPost("/{id:guid}/check", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CheckCameraCommand(id), ct)))
            .RequireAuthorization(Policies.Administration);

        return group;
    }
}
