using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Vision.Cameras;

public static class CameraEndpoints
{
    public static void MapCameraEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(VisionApi.Cameras);

        group.MapPut("/", (List<CameraRegistration> cameras, CameraSynchronizer synchronizer) =>
        {
            if (!cameras.All(IsValid) || cameras.Select(c => c.Id).Distinct().Count() != cameras.Count)
            {
                return Results.Problem(title: "Every camera needs a unique id, a name and a source.", statusCode: StatusCodes.Status400BadRequest);
            }

            synchronizer.ReplaceAll(cameras);
            return Results.NoContent();
        });

        group.MapPut("/{id:guid}", (Guid id, CameraRegistration camera, CameraSynchronizer synchronizer) =>
        {
            if (camera.Id != id || !IsValid(camera))
            {
                return Results.Problem(title: "The camera needs the id of the address, a name and a source.", statusCode: StatusCodes.Status400BadRequest);
            }

            synchronizer.Apply(camera);
            return Results.NoContent();
        });

        group.MapDelete("/{id:guid}", (Guid id, CameraSynchronizer synchronizer) =>
        {
            synchronizer.Remove(id);
            return Results.NoContent();
        });
    }

    private static bool IsValid(CameraRegistration camera) =>
        camera.Id != Guid.Empty && !string.IsNullOrWhiteSpace(camera.Name) && !string.IsNullOrWhiteSpace(camera.Source);
}
