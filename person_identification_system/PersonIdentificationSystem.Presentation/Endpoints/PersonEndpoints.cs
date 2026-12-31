using System.Security.Cryptography;
using MediatR;
using Microsoft.Net.Http.Headers;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Application.Faces.Commands.EnrollFace;
using PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;
using PersonIdentificationSystem.Application.Persons.Commands.DeletePerson;
using PersonIdentificationSystem.Application.Persons.Commands.RegisterPerson;
using PersonIdentificationSystem.Application.Persons.Queries.GetPersonAvatar;
using PersonIdentificationSystem.Application.Persons.Queries.GetPersonById;
using PersonIdentificationSystem.Application.Persons.Queries.ListPersons;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Endpoints;

public static class PersonEndpoints
{
    public static RouteGroupBuilder MapPersonEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/persons").WithTags("Persons")
            .RequireAuthorization(Policies.Biometrics);

        group.MapPost("/", async (RegisterPersonRequest request, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(new RegisterPersonCommand(request.FullName, request.ExternalReference, request.DateOfBirth, request.Gender), ct);
            return TypedResults.Created($"/api/persons/{id}", new { id });
        });

        group.MapGet("/", async ([AsParameters] ListPersonsRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListPersonsQuery(request.Page, request.PageSize, request.Search), ct);
            return TypedResults.Ok(result);
        });

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetPersonByIdQuery(id), ct);
            return TypedResults.Ok(result);
        });

        // The face picture shown in lists and on the live page. It changes only when a face is enrolled,
        // so the browser may keep it for a minute and then ask again with the tag.
        group.MapGet("/{id:guid}/avatar", async (Guid id, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            var avatar = await sender.Send(new GetPersonAvatarQuery(id), ct);
            if (avatar is null)
            {
                return Results.NotFound();
            }

            http.Response.Headers.CacheControl = "private, max-age=60";
            var tag = new EntityTagHeaderValue($"\"{Convert.ToHexString(SHA1.HashData(avatar))}\"");
            return Results.File(avatar, "image/jpeg", entityTag: tag);
        });

        // Where the cameras saw this person, in time order, split into visits.
        group.MapGet("/{id:guid}/trace", async (
            Guid id,
            [AsParameters] TraceRequest request,
            IDateTimeProvider clock,
            ISender sender,
            CancellationToken ct) =>
        {
            var to = request.To ?? clock.UtcNow;
            var from = request.From ?? to.AddHours(-24);
            var result = await sender.Send(new GetPersonTraceQuery(id, from, to, request.MinConfidence), ct);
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
