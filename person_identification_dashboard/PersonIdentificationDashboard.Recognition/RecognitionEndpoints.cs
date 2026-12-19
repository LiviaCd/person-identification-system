using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Recognition;

public static class RecognitionEndpoints
{
    public static void MapRecognitionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost(RecognitionApi.IdentifyFrame, (IdentifyFaceRequest request, RecognitionService recognition, CancellationToken ct) =>
            recognition.IdentifyAsync(request.Frame, request.Face, ct));

        app.MapPost(RecognitionApi.IdentifyPhoto, async (HttpRequest request, RecognitionService recognition, CancellationToken ct) =>
        {
            using var photo = await ReadAsync(request, ct);
            return OkOrNoFace(await recognition.IdentifyPhotoAsync(photo, ct));
        });

        app.MapPost("/api/persons/{personId:guid}/faces", async (Guid personId, HttpRequest request, RecognitionService recognition, CancellationToken ct) =>
        {
            using var photo = await ReadAsync(request, ct);
            return OkOrNoFace(await recognition.EnrollAsync(personId, photo, ct));
        });

        app.MapPost(RecognitionApi.QueryFaces, (Guid[] personIds, RecognitionService recognition, CancellationToken ct) =>
            recognition.GetFacesAsync(personIds, ct));

        app.MapPost(RecognitionApi.ImportFaces, async (ImportedTemplate[] templates, RecognitionService recognition, CancellationToken ct) =>
        {
            await recognition.ImportAsync(templates, ct);
            return Results.NoContent();
        });

        app.MapDelete("/api/persons/{personId:guid}", async (Guid personId, RecognitionService recognition, CancellationToken ct) =>
        {
            await recognition.RemovePersonAsync(personId, ct);
            return Results.NoContent();
        });
    }

    /// <summary>204 says the photo was read and has no face in it.</summary>
    private static IResult OkOrNoFace<T>(T? result) where T : class =>
        result is null ? Results.NoContent() : Results.Ok(result);

    private static async Task<MemoryStream> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var photo = new MemoryStream();
        await request.Body.CopyToAsync(photo, cancellationToken);
        photo.Position = 0;
        return photo;
    }
}
