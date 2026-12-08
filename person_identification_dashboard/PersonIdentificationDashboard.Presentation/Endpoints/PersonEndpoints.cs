using MediatR;
using PersonIdentificationDashboard.Application.Faces.Commands.EnrollFace;
using PersonIdentificationDashboard.Application.Persons.Commands.DeletePerson;
using PersonIdentificationDashboard.Application.Persons.Commands.RegisterPerson;
using PersonIdentificationDashboard.Application.Persons.Queries.GetPersonById;
using PersonIdentificationDashboard.Application.Persons.Queries.ListPersons;
using PersonIdentificationDashboard.Presentation.Auth;

namespace PersonIdentificationDashboard.Presentation.Endpoints;

public static class PersonEndpoints
{
    public static RouteGroupBuilder MapPersonEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/persons").WithTags("Persons")
            .RequireAuthorization(Policies.Biometrics);

        group.MapPost("/", async (RegisterPersonRequest request, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(new RegisterPersonCommand(request.FullName, request.ExternalReference), ct);
            return TypedResults.Created($"/api/persons/{id}", new { id });
        });

        group.MapGet("/", async ([AsParameters] ListPersonsRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListPersonsQuery(request.Page, request.PageSize), ct);
            return TypedResults.Ok(result);
        });

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetPersonByIdQuery(id), ct);
            return TypedResults.Ok(result);
        });

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeletePersonCommand(id), ct);
            return TypedResults.NoContent();
        });

        group.MapPost("/{id:guid}/faces", async (Guid id, IFormFile photo, ISender sender, CancellationToken ct) =>
        {
            await using var stream = photo.OpenReadStream();
            var faceTemplateId = await sender.Send(new EnrollFaceCommand(id, stream), ct);
            return TypedResults.Created($"/api/persons/{id}", new { faceTemplateId });
        }).DisableAntiforgery();

        return group;
    }
}

public sealed record RegisterPersonRequest(string FullName, string? ExternalReference);

public sealed record ListPersonsRequest(int Page = 1, int PageSize = 20);
