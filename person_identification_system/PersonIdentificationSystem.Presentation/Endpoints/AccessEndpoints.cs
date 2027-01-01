using MediatR;
using PersonIdentificationSystem.Application.Access.Queries.GetAccessEventImage;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Endpoints;

public static class AccessEndpoints
{
    public static void MapAccessEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/access-events/{id:guid}/image", async (Guid id, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var jpeg = await sender.Send(new GetAccessEventImageQuery(id), ct);
                if (jpeg is null)
                {
                    return Results.NotFound();
                }

                // Biometric data: not to be kept by a browser or a proxy after it is removed here.
                response.Headers.CacheControl = "no-store";
                response.Headers.XContentTypeOptions = "nosniff";
                return Results.File(jpeg, "image/jpeg");
            })
            .WithTags("Access")
            .RequireAuthorization(Policies.AccessControl, Policies.AccessLog);
}
