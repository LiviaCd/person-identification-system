using PersonIdentificationSystem.Contracts.Organizations;
using PersonIdentificationSystem.Application.Common.Interfaces;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Infrastructure.Video;

namespace PersonIdentificationSystem.Presentation.Endpoints;

/// <summary>For the Vision service only: it signs in with the shared key, not with an account.</summary>
public static class InternalEndpoints
{
    public static void MapInternalEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/internal/persons/{id:guid}/name", async (
            Guid id,
            HttpContext context,
            IOptions<VisionOptions> options,
            IPersonRepository persons,
            ICurrentOrganization organization,
            CancellationToken cancellationToken) =>
        {
            var given = Encoding.UTF8.GetBytes(context.Request.Headers[DashboardApi.ApiKeyHeader].ToString());
            if (string.IsNullOrWhiteSpace(options.Value.ApiKey)
                || !CryptographicOperations.FixedTimeEquals(given, Encoding.UTF8.GetBytes(options.Value.ApiKey)))
            {
                return Results.Unauthorized();
            }

            if (!Guid.TryParse(context.Request.Headers[OrganizationHeader.Name], out var organizationId))
            {
                return Results.BadRequest();
            }

            organization.Use(organizationId);
            var person = await persons.GetByIdAsync(id, cancellationToken);
            return person is null ? Results.NotFound() : Results.Ok(new PersonName(person.FullName));
        }).AllowAnonymous();
}
