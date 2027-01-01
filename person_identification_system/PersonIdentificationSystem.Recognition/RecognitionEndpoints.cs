using PersonIdentificationSystem.Contracts.Organizations;
using PersonIdentificationSystem.Contracts.Recognition;

namespace PersonIdentificationSystem.Recognition;

public static class RecognitionEndpoints
{
    public static void MapRecognitionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost(RecognitionApi.IdentifyFrame, (IdentifyFaceRequest request, HttpRequest http, RecognitionService recognition, CancellationToken ct) =>
            recognition.IdentifyAsync(Organization(http), request.Frame, request.Face, ct));

        app.MapPost(RecognitionApi.IdentifyPhoto, async (HttpRequest request, RecognitionService recognition, CancellationToken ct) =>
        {
            using var photo = await ReadAsync(request, ct);
            return OkOrNoFace(await recognition.IdentifyPhotoAsync(Organization(request), photo, ct));
        });

        app.MapPost("/api/persons/{personId:guid}/faces", async (Guid personId, HttpRequest request, RecognitionService recognition, CancellationToken ct) =>
        {
            using var photo = await ReadAsync(request, ct);
            return OkOrNoFace(await recognition.EnrollAsync(Organization(request), personId, photo, ct));
        });

        app.MapPost(RecognitionApi.QueryFaces, (Guid[] personIds, HttpRequest request, RecognitionService recognition, CancellationToken ct) =>
            recognition.GetFacesAsync(Organization(request), personIds, ct));

        app.MapDelete("/api/persons/{personId:guid}/faces/{templateId:guid}", async (Guid personId, Guid templateId, HttpRequest request, RecognitionService recognition, CancellationToken ct) =>
        {
            await recognition.RemoveFaceAsync(Organization(request), personId, templateId, ct);
            return Results.NoContent();
        });

        app.MapDelete("/api/persons/{personId:guid}", async (Guid personId, HttpRequest request, RecognitionService recognition, CancellationToken ct) =>
        {
            await recognition.RemovePersonAsync(Organization(request), personId, ct);
            return Results.NoContent();
        });
    }

    // Without it there is no telling whose faces to look at, so the request is refused.
    private static Guid Organization(HttpRequest request) =>
        Guid.TryParse(request.Headers[OrganizationHeader.Name], out var id) && id != Guid.Empty
            ? id
            : throw new BadHttpRequestException($"Send {OrganizationHeader.Name}.");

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
