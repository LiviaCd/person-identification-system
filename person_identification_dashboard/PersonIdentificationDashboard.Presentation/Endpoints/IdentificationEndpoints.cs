using MediatR;
using PersonIdentificationDashboard.Application.Identification.Commands.IdentifyPerson;
using PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationHistory;
using PersonIdentificationDashboard.Presentation.Auth;

namespace PersonIdentificationDashboard.Presentation.Endpoints;

public static class IdentificationEndpoints
{
    public static RouteGroupBuilder MapIdentificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identifications").WithTags("Identification")
            .RequireAuthorization(Policies.Biometrics);

        group.MapPost("/", async (IFormFile photo, ISender sender, CancellationToken ct) =>
        {
            await using var stream = photo.OpenReadStream();
            var result = await sender.Send(new IdentifyPersonCommand(stream), ct);
            return TypedResults.Ok(result);
        }).DisableAntiforgery();

        group.MapGet("/", async ([AsParameters] HistoryRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetIdentificationHistoryQuery(request.Page, request.PageSize), ct);
            return TypedResults.Ok(result);
        });

        return group;
    }
}

public sealed record HistoryRequest(int Page = 1, int PageSize = 20);
